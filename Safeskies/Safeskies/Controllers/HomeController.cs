using Microsoft.AspNetCore.Mvc;
using Safeskies.Services;

namespace Safeskies.Controllers
{
    public class HomeController : Controller
    {
        private readonly WeatherServices _weatherService = new WeatherServices();

        public async Task<IActionResult> Index()
        {
            var weatherInfo = await _weatherService.GetWeatherAsync();
            ViewBag.Weather = weatherInfo;
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }
    }
}
