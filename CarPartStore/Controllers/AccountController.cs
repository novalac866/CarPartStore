using Microsoft.AspNetCore.Mvc;

namespace CarPartStore.Controllers
{
    public class AccountController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
