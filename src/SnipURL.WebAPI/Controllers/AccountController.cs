using Microsoft.AspNetCore.Mvc;

namespace SnipURL.WebAPI.Controllers;

public class AccountController : Controller
{
    [HttpGet("account/login")]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View("~/Views/Home/Login.cshtml");
    }

    [HttpGet("account/register")]
    public IActionResult Register() => View("~/Views/Home/Register.cshtml");

    [HttpGet("account/logout")]
    public IActionResult Logout()
    {
        Response.Cookies.Delete("access_token");
        return RedirectToAction("Login");
    }
}
