using Microsoft.AspNetCore.Mvc;

namespace ByteBoard.Controllers
{
    public class LandingController : Controller
    {
        // GET: /
        public IActionResult Index()
        {
            return View();
        }

        // GET: /Landing/About
        public IActionResult About()
        {
            return View();
        }

        // GET: /Landing/Rules
        public IActionResult Rules()
        {
            return View();
        }

        // GET: /Landing/Contact
        public IActionResult Contact()
        {
            return View();
        }
    }
}
