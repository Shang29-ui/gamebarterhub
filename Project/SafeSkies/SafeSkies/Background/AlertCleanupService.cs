using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading;
using System.Threading.Tasks;
using SafeSkies.Models;
using Microsoft.AspNetCore.SignalR;
using SafeSkies.Hubs;
using System.Linq;

namespace SafeSkies.Background
{
    // Periodically remove expired alerts and notify connected clients
    public class AlertCleanupService : BackgroundService
    {
        private readonly ILogger<AlertCleanupService> _logger;
        private readonly IServiceProvider _services;
        private readonly IHubContext<WeatherHub> _hubContext;

        public AlertCleanupService(ILogger<AlertCleanupService> logger, IServiceProvider services, IHubContext<WeatherHub> hubContext)
        {
            _logger = logger;
            _services = services;
            _hubContext = hubContext;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // run every 5 minutes
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _services.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                    var expirationHours = 12;
                    var cutoff = DateTime.Now.AddHours(-expirationHours);

                    var expired = db.WeatherAlerts
                                    .Where(a => a.Timestamp < cutoff)
                                    .ToList();

                    if (expired.Any())
                    {
                        foreach (var a in expired)
                        {
                            db.WeatherAlerts.Remove(a);
                        }

                        await db.SaveChangesAsync(stoppingToken);

                        foreach (var a in expired)
                        {
                            // notify clients
                            await _hubContext.Clients.All.SendAsync("RemoveWeatherAlert", a.Id, cancellationToken: stoppingToken);
                        }

                        _logger.LogInformation("Removed {Count} expired weather alerts", expired.Count);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error cleaning up alerts");
                }

                try { await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken); } catch { }
            }
        }
    }
}
