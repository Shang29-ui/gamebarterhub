using System.Collections.Generic;
using System.Text.Json;

namespace SafeSkies.Models
{
    public class HomeViewModel
    {
        public List<WeatherAlert> Alerts { get; set; } = new List<WeatherAlert>();
        public string CurrentWeather { get; set; }
        public string Region { get; set; }
        public double MapLat { get; set; }
        public double MapLon { get; set; }
        public IEnumerable<JsonElement> Forecast { get; set; }
    }
}
