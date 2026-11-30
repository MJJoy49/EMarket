using Microsoft.AspNetCore.Mvc;

namespace EMarket.Web.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            // Small message after a redirect (for example password changed)
            ViewData["Toast"] = TempData["Toast"];

            // A popup message sent from another action (after a redirect)
            if (TempData["OpenModal"] != null)
            {
                ViewData["OpenModal"] = TempData["OpenModal"];
                ViewData["Message"] = TempData["Message"];
                ViewData["IsError"] = false;
            }
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View();
        }
    }
}
