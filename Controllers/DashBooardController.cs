using Microsoft.AspNetCore.Mvc;

namespace ALARBA_SITIN_SYSTEM.Controllers
{
    public class DashBooardController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
