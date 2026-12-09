using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SLib23T1080004.WebApp.Controllers
{
    [Authorize(Roles = WebUserRoles.Employee)]

    public class BorrowingController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
