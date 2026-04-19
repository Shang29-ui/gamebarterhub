using Microsoft.AspNetCore.Mvc;

namespace SafeSkies.Controllers
{
    public class HazardMapsController : Controller
    {
        public IActionResult FloodMaps()
        {
            return View();
        }

        public IActionResult TyphoonTracks()
        {
            return View();
        }

        public IActionResult SatelliteImages()
        {
            return View();
        }
    }
}
