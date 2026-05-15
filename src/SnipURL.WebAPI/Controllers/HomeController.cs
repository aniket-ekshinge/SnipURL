using Microsoft.AspNetCore.Mvc;

namespace SnipURL.WebAPI.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => View();
    public IActionResult Login() => View("~/Views/Home/Login.cshtml");
    public IActionResult Register() => View("~/Views/Home/Register.cshtml");
    public IActionResult Error() => View("~/Views/Shared/Error.cshtml");
}
