using Microsoft.AspNetCore.Mvc;

namespace ALARBA_SITIN_SYSTEM.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index() => RedirectToAction("Login", "Account");

        public IActionResult Error() => View();
    }
}
