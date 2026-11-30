using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace SLib23T1080004.WebApp.Controllers
{
    [Authorize]   
    public class AccountController : Controller
    {
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }
        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Login(string username, string password)
        {
            //TODO: Kiểm tra thông tin đăng nhập đúng hay không
            //if (username != "admin")
            //{
            //    ModelState.AddModelError("Error", "Đăng nhập thất bại");
            //    return View();
            //}

            //Tạo thông tin của người dùng để ghi trong giấy chứng nhận
            WebUserData userData = new WebUserData()
            {
                UserId = username,
                UserName = username,
                DisplayName = username,
                Email = "admin@gmail.com",
                Roles = new List<string>()
                {
                    WebUserRoles.Administrator,
                    WebUserRoles.Employee
                }
            };

            //Đăng nhập cấp giấy chứng nhận (cookie) cho người dùng
            await HttpContext.SignInAsync(userData.CreatePrincipal());

            //Quay về trang chủ
            return RedirectToAction("Index", "Home");
        }
    
    public async Task<IActionResult> Logout()
        {
            //Xóa cookie xác thực
            await HttpContext.SignOutAsync();
            //Quay về trang đăng nhập
            return RedirectToAction("Login");
        }
    }
}