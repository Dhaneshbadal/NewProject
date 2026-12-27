using FrontendMqttnet.Models;
using FrontendMqttnet.Services;
using FrontendMqttnet.ViewModels;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace FrontendMqttnet.Controllers
{
    public class HomeController : Controller
    {
        private readonly UserService _userService;
        private readonly ClientService _clientService;

        public HomeController(UserService userService, ClientService clientService)
        {
            _userService = userService;
            _clientService = clientService;
        }

        public async Task<IActionResult> Index()
        {
            var token = HttpContext.Session.GetString("AccessToken");

            // Check if user is logged in
            if (string.IsNullOrEmpty(token))
            {
                return RedirectToAction("Login", "Login");
            }

            try
            {
                // Get all users from API
                //var users = await _userService.GetAllUsersAsync(token);

                //// Send total user count to the dashboard view
                //ViewBag.TotalUsers = users.Count;

                // Get all connected clients
                var clients = await _clientService.GetConnectedClientsAsync(token);
                ViewBag.TotalClients = clients.Count;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Dashboard error: " + ex.Message);

                // Set default value if API fails
                ViewBag.TotalUsers = 0;
            }

            return View();
        }
        [HttpGet]
        public async Task<IActionResult> ListUser()
        {
            var token =
                HttpContext.Session.GetString("AccessToken");

            if (string.IsNullOrEmpty(token))
            {
                return RedirectToAction(
                    "Login",
                    "Login");
            }

            var users =
                await _userService.GetAllUsersAsync(token);

            return View(users);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id
                    ?? HttpContext.TraceIdentifier
            });
        }
    }
}