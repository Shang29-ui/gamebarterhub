using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using SafeSkies.Services;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace SafeSkies.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    public class GeocodeController : ControllerBase
    {
        private readonly IConfiguration _config;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly GeocodingService _geocodingService;

        public GeocodeController(IConfiguration config, IHttpClientFactory httpClientFactory, GeocodingService geocodingService)
        {
            _config = config;
            _httpClientFactory = httpClientFactory;
            _geocodingService = geocodingService;
        }

        // GET api/geocode?q=manila
        [HttpGet]
        public async Task<IActionResult> Get([FromQuery(Name = "q")] string q)
        {
            if (string.IsNullOrWhiteSpace(q)) return BadRequest("Query required");

            var token = _config["Mapbox:AccessToken"];
            if (!string.IsNullOrEmpty(token))
            {
                // Use Mapbox to provide suggestions
                var client = _httpClientFactory.CreateClient();
                var url = $"https://api.mapbox.com/geocoding/v5/mapbox.places/{System.Net.WebUtility.UrlEncode(q)}.json?autocomplete=true&types=place,locality,neighborhood&limit=6&access_token={System.Net.WebUtility.UrlEncode(token)}";
                try
                {
                    var resp = await client.GetStringAsync(url);
                    // Return the raw Mapbox response to the client - client will parse features
                    return Content(resp, "application/json");
                }
                catch
                {
                    // Fall back to nominatim
                }
            }

            // Fallback: Nominatim
            var list = await _geocodingService.SearchNominatimAsync(q, 6);
            var outList = new List<object>();
            foreach (var item in list)
            {
                outList.Add(new { place = item.place, lat = item.lat, lon = item.lon });
            }
            return Ok(outList);
        }
    }
}
