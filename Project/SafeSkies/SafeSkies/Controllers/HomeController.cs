using Microsoft.AspNetCore.Mvc;
using SafeSkies.Models;
using Microsoft.Extensions.Configuration;
using SafeSkies.Services;
using System.Linq;
using System.Threading.Tasks;

namespace SafeSkies.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly WeatherServices _weatherService;
        private readonly GeocodingService _geocodingService;
        private readonly IConfiguration _configuration;

        public HomeController(ApplicationDbContext context, WeatherServices weatherService, GeocodingService geocodingService, IConfiguration configuration)
        {
            _context = context;
            _weatherService = weatherService;
            _geocodingService = geocodingService;
            _configuration = configuration;
        }

        public async Task<IActionResult> Index(string region = "Luzon")
        {
            // Alerts from DB
            var alerts = _context.WeatherAlerts
                                 .OrderByDescending(a => a.Timestamp)
                                 .Take(10)
                                 .ToList();

            // Normalize input
            var q = (region ?? string.Empty).Trim();
            var key = q.ToLowerInvariant();

            // Known city coordinates (common Philippine cities)
            var cityCoords = new System.Collections.Generic.Dictionary<string, (double lat, double lon)>
            {
                ["manila"] = (14.5995, 120.9842),
                ["cebu"] = (10.3157, 123.8854),
                ["cebu city"] = (10.3157, 123.8854),
                ["davao"] = (7.1907, 125.4553),
                ["davao city"] = (7.1907, 125.4553),
                ["iloilo"] = (10.7202, 122.5621),
                ["bacolod"] = (10.6769, 122.5621),
                ["cagayan de oro"] = (8.4542, 124.6319),
                ["cdo"] = (8.4542, 124.6319),
                ["zamboanga"] = (6.9214, 122.0790),
                ["baguio"] = (16.4023, 120.5960),
                ["laoag"] = (18.1989, 120.5936),
                ["legazpi"] = (13.1339, 123.7420),
                ["tuguegarao"] = (17.6131, 121.7269),
                ["quezon city"] = (14.6760, 121.0437),
                ["quezon"] = (14.6760, 121.0437),
                ["makati"] = (14.5547, 121.0244),
                ["marikina"] = (14.6507, 121.1023),
                ["subic"] = (14.7944, 120.2660),
            };

            (double lat, double lon) coords;
            (double lat, double lon)? geo = null;
            var attemptedGeo = false;

            if (!string.IsNullOrEmpty(key) && cityCoords.TryGetValue(key, out var c))
            {
                coords = c;
            }
            else
            {
                // Try geocoding arbitrary place names using Nominatim
                if (!string.IsNullOrEmpty(key))
                {
                    attemptedGeo = true;
                    geo = await _geocodingService.GeocodeAsync(q);
                }

                if (geo.HasValue)
                {
                    coords = geo.Value;
                }
                else
                {
                    // Map region to coordinates
                    coords = key switch
                    {
                        "luzon" => (16.0, 121.0),
                        "visayas" => (11.0, 124.0),
                        "mindanao" => (8.5, 125.0),
                        _ => (15.3, 119.9)
                    };
                }
            }

            // Provide Mapbox token and geocode status to the view
            ViewData["MapboxToken"] = _configuration?["Mapbox:AccessToken"] ?? string.Empty;
            if (attemptedGeo && !geo.HasValue && !string.IsNullOrEmpty(key) && !new[] { "luzon", "visayas", "mindanao" }.Contains(key))
            {
                ViewData["GeocodeMessage"] = "Location not found — showing default region.";
            }
            else
            {
                ViewData["GeocodeMessage"] = string.Empty;
            }

            // Build strongly-typed view model
            var model = new HomeViewModel
            {
                Alerts = alerts,
                Region = region,
                MapLat = coords.lat,
                MapLon = coords.lon,
                CurrentWeather = await _weatherService.GetWeatherAsync(coords.lat, coords.lon),
                Forecast = null
            };

            return View(model);
        }

        // ✅ Privacy page
        public IActionResult Privacy()
        {
            return View();
        }
    }
}