using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SLib23T1080004.WebApp.Controllers
{
    [Authorize]

    public class ReturnsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
