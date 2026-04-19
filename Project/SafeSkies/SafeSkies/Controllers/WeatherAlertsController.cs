using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authorization;
using SafeSkies.Hubs;
using SafeSkies.Models;
using SafeSkies.Services;
using System.Threading.Tasks;
using System;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Collections.Generic;

namespace SafeSkies.Controllers
{
    public class WeatherAlertsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IHubContext<WeatherHub> _hubContext;
        private readonly WeatherAlertSmsService _smsService;
        private const string ApiKey = "3c6de1fb2344bf7e59f123edd1fae487";

        private static readonly List<(string City, double Lat, double Lon)> PhCities = new()
        {
            ("Metro Manila", 14.5995, 120.9842),
            ("Cebu City", 10.3157, 123.8854),
            ("Davao City", 7.1907, 125.4553),
            ("Iloilo City", 10.7202, 122.5621),
            ("Cagayan de Oro", 8.4542, 124.6319),
            ("Zamboanga City", 6.9214, 122.0790),
            ("Baguio City", 16.4023, 120.5960),
            ("Tacloban City", 11.2543, 125.0000)
        };

        private static Dictionary<string, DateTime> _lastSmsSent = new();

        public WeatherAlertsController(ApplicationDbContext context, IHubContext<WeatherHub> hubContext, WeatherAlertSmsService smsService)
        {
            _context = context;
            _hubContext = hubContext;
            _smsService = smsService;
        }

        public IActionResult Index()
        {
            var alerts = _context.WeatherAlerts
                                 .OrderByDescending(a => a.Timestamp)
                                 .ToList();
            return View(alerts);
        }

        [HttpGet]
        public async Task<IActionResult> GetLiveAlerts()
        {
            var alerts = new List<object>();
            using var http = new HttpClient();

            foreach (var (city, lat, lon) in PhCities)
            {
                try
                {
                    var url = $"https://api.openweathermap.org/data/2.5/weather?lat={lat}&lon={lon}&appid={ApiKey}&units=metric";
                    var response = await http.GetStringAsync(url);
                    var doc = JsonDocument.Parse(response);
                    var root = doc.RootElement;

                    var temp = root.GetProperty("main").GetProperty("temp").GetDouble();
                    var humidity = root.GetProperty("main").GetProperty("humidity").GetInt32();
                    var windSpeed = root.GetProperty("wind").GetProperty("speed").GetDouble();
                    var description = root.GetProperty("weather")[0].GetProperty("description").GetString();

                    string severity = "Low";
                    string message = $"{description}, Temp: {temp}°C, Humidity: {humidity}%, Wind: {windSpeed} m/s";

                    if (windSpeed >= 17.2) severity = "High";
                    else if (windSpeed >= 10 || temp >= 38 || humidity >= 90) severity = "Medium";

                    if (severity == "High" || severity == "Medium")
                    {
                        var lastSent = _lastSmsSent.ContainsKey(city) ? _lastSmsSent[city] : DateTime.MinValue;
                        if ((DateTime.Now - lastSent).TotalHours >= 3)
                        {
                            await _smsService.NotifyUsersAsync(city, severity, char.ToUpper(message[0]) + message[1..]);
                            _lastSmsSent[city] = DateTime.Now;
                        }
                    }

                    alerts.Add(new
                    {
                        location = city,
                        severity,
                        message = char.ToUpper(message[0]) + message[1..],
                        timestamp = DateTime.Now.ToString("MMMM dd, yyyy hh:mm tt")
                    });
                }
                catch { }
            }

            return Json(alerts);
        }

        [HttpGet]
        public IActionResult GetLatest(int take = 10)
        {
            var expirationHours = 12;
            var cutoff = DateTime.Now.AddHours(-expirationHours);
            var alerts = _context.WeatherAlerts
                                 .Where(a => a.Timestamp >= cutoff)
                                 .OrderByDescending(a => a.Timestamp)
                                 .Take(take)
                                 .Select(a => new {
                                     a.Id,
                                     a.Location,
                                     a.Severity,
                                     a.Message,
                                     Timestamp = a.Timestamp.ToString("o")
                                 })
                                 .ToList();
            return Json(alerts);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([FromBody] WeatherAlert alert)
        {
            if (alert == null) return BadRequest();
            alert.Timestamp = DateTime.Now;
            _context.WeatherAlerts.Add(alert);
            await _context.SaveChangesAsync();
            await _hubContext.Clients.All.SendAsync("ReceiveWeatherAlert", new
            {
                id = alert.Id,
                location = alert.Location,
                severity = alert.Severity,
                message = alert.Message,
                timestamp = alert.Timestamp.ToString("o")
            });
            return CreatedAtAction(nameof(GetLatest), new { id = alert.Id }, alert);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var alert = await _context.WeatherAlerts.FindAsync(id);
            if (alert == null) return NotFound();
            _context.WeatherAlerts.Remove(alert);
            await _context.SaveChangesAsync();
            await _hubContext.Clients.All.SendAsync("RemoveWeatherAlert", id);
            return NoContent();
        }

        public IActionResult Advisories() => View();
        public IActionResult PressReleases() => View();
        public IActionResult Updates() => View();

        // ✅ Test SMS - remove this after testing!
        // ✅ Test SMS - remove this after testing!
        [HttpGet]
        public async Task<IActionResult> TestSms()
        {
            await _smsService.NotifyUsersAsync("Metro Manila", "High", "Test alert - Strong winds detected.");
            return Content("SMS sent! Check your phone and Semaphore dashboard.");
        }
    }
}