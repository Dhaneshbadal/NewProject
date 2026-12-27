using FrontendMqttnet.Services;
using FrontendMqttnet.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace FrontendMqttnet.Controllers
{
    public class LoginController : Controller
    {
        private readonly LoginService _loginService;

        public LoginController(LoginService loginService)
        {
            _loginService = loginService;
        }
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Login(
            LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result =
                await _loginService.LoginAsync(model);

            if (result == null)
            {
                ModelState.AddModelError(
                    "",
                    "Invalid username or password.");

                return View(model);
            }

            // Login successful
            HttpContext.Session.SetString(
                "AccessToken",
                result.AccessToken);

            HttpContext.Session.SetString(
                "Username",
                result.Username);

            HttpContext.Session.SetString(
                "Role",
                result.Role);

            return RedirectToAction(
                "Index",
                "Home");
        }
[HttpPost]
[ValidateAntiForgeryToken]
public IActionResult Logout()
        {
            // Remove the JWT token
            HttpContext.Session.Remove("AccessToken");

            // Clear all session data
            HttpContext.Session.Clear();

            // Redirect to Login page
            return RedirectToAction(
                "Login",
                "Login");
        }
    }
}
