using System;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using System.Collections.Generic;
using System;

namespace SafeSkies.Services
{
    public class GeocodingService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IMemoryCache _cache;

        public GeocodingService(IHttpClientFactory httpClientFactory, IMemoryCache cache)
        {
            _httpClientFactory = httpClientFactory;
            _cache = cache;
        }

        /// <summary>
        /// Try to geocode the provided query using Nominatim (OpenStreetMap).
        /// Returns null if not found.
        /// </summary>
        public async Task<(double lat, double lon)?> GeocodeAsync(string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return null;
            // Use cache to avoid repeated lookups
            var cacheKey = $"geocode:single:{query.ToLowerInvariant()}";
            if (_cache.TryGetValue(cacheKey, out (double lat, double lon)? cached))
            {
                return cached;
            }

            var client = _httpClientFactory.CreateClient();
            // Nominatim requires a valid User-Agent
            if (!client.DefaultRequestHeaders.UserAgent.TryParseAdd("SafeSkies/1.0")) { }

            var url = $"https://nominatim.openstreetmap.org/search?q={Uri.EscapeDataString(query)}&format=json&limit=1";

            try
            {
                var resp = await client.GetStringAsync(url);
                using var doc = JsonDocument.Parse(resp);
                var root = doc.RootElement;
                if (root.ValueKind != JsonValueKind.Array || root.GetArrayLength() == 0)
                {
                    _cache.Set(cacheKey, null as (double,double)?, TimeSpan.FromHours(1));
                    return null;
                }
                var first = root[0];
                if (first.TryGetProperty("lat", out var latEl) && first.TryGetProperty("lon", out var lonEl))
                {
                    if (double.TryParse(latEl.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var lat)
                        && double.TryParse(lonEl.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var lon))
                    {
                        var result = (lat, lon);
                        _cache.Set(cacheKey, result, TimeSpan.FromDays(1));
                        return result;
                    }
                }

                _cache.Set(cacheKey, null as (double,double)?, TimeSpan.FromHours(1));
                return null;
            }
            catch
            {
                // Swallow errors and return null to allow fallback behavior
                _cache.Set(cacheKey, null as (double,double)?, TimeSpan.FromMinutes(5));
                return null;
            }
        }

        /// <summary>
        /// Search Nominatim for a list of places (place name + coordinates). Results are cached.
        /// </summary>
        public async Task<List<(string place, double lat, double lon)>> SearchNominatimAsync(string query, int limit = 6)
        {
            var list = new List<(string place, double lat, double lon)>();
            if (string.IsNullOrWhiteSpace(query)) return list;

            var cacheKey = $"geocode:search:{query.ToLowerInvariant()}:{limit}";
            if (_cache.TryGetValue(cacheKey, out List<(string place, double lat, double lon)> cached))
            {
                return cached;
            }

            var client = _httpClientFactory.CreateClient();
            if (!client.DefaultRequestHeaders.UserAgent.TryParseAdd("SafeSkies/1.0")) { }
            var url = $"https://nominatim.openstreetmap.org/search?q={Uri.EscapeDataString(query)}&format=json&limit={limit}";

            try
            {
                var resp = await client.GetStringAsync(url);
                using var doc = JsonDocument.Parse(resp);
                var root = doc.RootElement;
                if (root.ValueKind != JsonValueKind.Array) return list;

                foreach (var el in root.EnumerateArray())
                {
                    var place = el.GetProperty("display_name").GetString() ?? string.Empty;
                    var latStr = el.GetProperty("lat").GetString();
                    var lonStr = el.GetProperty("lon").GetString();
                    if (double.TryParse(latStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var lat)
                        && double.TryParse(lonStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var lon))
                    {
                        list.Add((place, lat, lon));
                    }
                }

                _cache.Set(cacheKey, list, TimeSpan.FromHours(6));
                return list;
            }
            catch
            {
                _cache.Set(cacheKey, list, TimeSpan.FromMinutes(5));
                return list;
            }
        }
    }
}
