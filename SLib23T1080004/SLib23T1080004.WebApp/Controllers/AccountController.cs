using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using SLib23T1080004.BussinesLayer;

namespace SLib23T1080004.WebApp.Controllers;

[Authorize]
public class AccountController : Controller
{
    private readonly EmployeeService _employees;
    public AccountController(EmployeeService employees) => _employees = employees;

    [AllowAnonymous, HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string? username, string? password, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        ViewData["Username"] = username;
        var employee = await _employees.AuthenticateAsync(username, password);
        if (employee == null)
        {
            ModelState.AddModelError("", "Email hoặc mật khẩu không đúng, hoặc tài khoản không được phép đăng nhập.");
            return View();
        }
        var userData = new WebUserData
        {
            UserId = employee.EmployeeId.ToString(),
            UserName = employee.Email,
            DisplayName = employee.FullName,
            Email = employee.Email,
            Roles = new List<string> { employee.Role == 0 ? WebUserRoles.Employee : WebUserRoles.Administrator }
        };
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, userData.CreatePrincipal());
        if (Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl!);
        return RedirectToAction("Index", "Home");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }
}
