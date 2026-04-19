using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace Safeskies.Services
{
    public class WeatherServices
    {
        private readonly HttpClient _httpClient = new HttpClient();

        public async Task<string> GetWeatherAsync()
        {
            string url = "https://api.open-meteo.com/v1/forecast?latitude=15.3&longitude=119.9&current_weather=true";
            var response = await _httpClient.GetStringAsync(url);
            var data = JObject.Parse(response);

            var current = data["current_weather"];
            if (current != null)
            {
                var temp = current["temperature"]?.ToString() ?? "N/A";
                var wind = current["windspeed"]?.ToString() ?? "N/A";
                return $"Temp: {temp}°C, Wind: {wind} km/h";
            }

            return "Weather data not available.";
        }
    }
}
