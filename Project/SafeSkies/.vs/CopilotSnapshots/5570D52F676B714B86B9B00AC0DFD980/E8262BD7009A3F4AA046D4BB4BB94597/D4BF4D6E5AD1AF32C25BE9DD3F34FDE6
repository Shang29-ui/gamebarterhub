using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;
using SafeSkies.Services;

namespace SafeSkies.Background
{
    public class WeatherUpdateService : BackgroundService
    {
        private readonly ILogger<WeatherUpdateService> _logger;
        private readonly IServiceScopeFactory _scopeFactory;

        public WeatherUpdateService(ILogger<WeatherUpdateService> logger, IServiceScopeFactory scopeFactory)
        {
            _logger = logger;
            _scopeFactory = scopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // ✅ Luzon cities with coordinates
            var luzonCities = new (string Name, double Lat, double Lon)[]
            {
                ("Manila", 14.5995, 120.9842),
                ("Baguio", 16.4023, 120.5960),
                ("Tuguegarao", 17.6131, 121.7269),
                ("Laoag", 18.1989, 120.5936),
                ("Legazpi", 13.1339, 123.7420)
            };

            while (!stoppingToken.IsCancellationRequested)
            {
                foreach (var city in luzonCities)
                {
                    try
                    {
                        // Resolve the scoped WeatherServices inside a scope
                        using var scope = _scopeFactory.CreateScope();
                        var weatherServices = scope.ServiceProvider.GetRequiredService<SafeSkies.Services.WeatherServices>();

                        var forecast = await weatherServices.GetWeatherAsync(city.Lat, city.Lon);
                        _logger.LogInformation($"Broadcasted {city.Name} weather: {forecast}");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Error broadcasting weather for {city.Name}");
                    }
                }

                // Wait 30 seconds before next round
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
        }
    }
}