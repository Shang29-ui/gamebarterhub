using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Microsoft.AspNetCore.SignalR;
using SafeSkies.Hubs; // ✅ Needed for WeatherHub
using Microsoft.Extensions.Logging;
using System;
using System.Net.Sockets;

namespace SafeSkies.Services
{
    public class WeatherServices
    {
        // reuse a single HttpClient to avoid socket exhaustion
        private static readonly HttpClient _httpClient = new HttpClient();
        private readonly IHubContext<WeatherHub> _hubContext;
        private readonly ILogger<WeatherServices> _logger;

        // Inject HubContext and Logger so we can broadcast updates and log failures
        public WeatherServices(IHubContext<WeatherHub> hubContext, ILogger<WeatherServices> logger)
        {
            _hubContext = hubContext;
            _logger = logger;
        }

        // Accept city or coordinates dynamically
        public async Task<string> GetWeatherAsync(double latitude, double longitude)
        {
            string url = $"https://api.open-meteo.com/v1/forecast?latitude={latitude}&longitude={longitude}&current_weather=true";

            try
            {
                var response = await _httpClient.GetStringAsync(url);
                if (string.IsNullOrWhiteSpace(response))
                {
                    _logger.LogWarning("Empty response from weather API for {Lat},{Lon}", latitude, longitude);
                    return "Weather data not available.";
                }

                var data = JObject.Parse(response);
                var current = data["current_weather"];

                string result;
                if (current != null)
                {
                    var temp = current["temperature"]?.ToString() ?? "N/A";
                    var wind = current["windspeed"]?.ToString() ?? "N/A";
                    result = $"Temp: {temp}°C, Wind: {wind} km/h";
                }
                else
                {
                    result = "Weather data not available.";
                }

                // Broadcast to all connected clients (best-effort)
                try
                {
                    await _hubContext.Clients.All.SendAsync("ReceiveWeatherUpdate", "SafeSkies", result);
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Failed to broadcast weather update");
                }

                return result;
            }
            catch (HttpRequestException ex) when (ex.InnerException is SocketException || ex is HttpRequestException)
            {
                // Network/DNS errors - offline
                _logger.LogWarning(ex, "Weather API unreachable (offline) for {Lat},{Lon}", latitude, longitude);
                var offlineMsg = "Weather unavailable (offline).";
                try { await _hubContext.Clients.All.SendAsync("ReceiveWeatherUpdate", "SafeSkies", offlineMsg); } catch { }
                return offlineMsg;
            }
            catch (SocketException ex)
            {
                _logger.LogWarning(ex, "Socket error when contacting weather API for {Lat},{Lon}", latitude, longitude);
                var offlineMsg = "Weather unavailable (offline).";
                try { await _hubContext.Clients.All.SendAsync("ReceiveWeatherUpdate", "SafeSkies", offlineMsg); } catch { }
                return offlineMsg;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while fetching weather for {Lat},{Lon}", latitude, longitude);
                return "Weather unavailable.";
            }
        }
    }
}
