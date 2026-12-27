using FrontendMqttnet.Services;
using FrontendMqttnet.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace FrontendMqttnet.Controllers
{
    public class UserController : Controller
    {
        private readonly UserService _userService;
        private readonly RoleService _roleService;

        public UserController(
            UserService userService,
            RoleService roleService)
        {
            _userService = userService;
            _roleService = roleService;
        }

        // GET: /User/AddUser
        [HttpGet]
        public async Task<IActionResult> AddUser()
        {
            var token =
                HttpContext.Session.GetString("AccessToken");

            if (string.IsNullOrEmpty(token))
            {
                TempData["ErrorMessage"] =
                    "You are not logged in.";

                return RedirectToAction(
                    "Login",
                    "Login");
            }

            await PopulateAddUserFormDataAsync(token);

            return View();
        }

        // POST: /User/AddUser
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddUser(
            AddUserViewModel model)
        {
            var token =
                HttpContext.Session.GetString("AccessToken");

            if (string.IsNullOrEmpty(token))
            {
                TempData["ErrorMessage"] =
                    "You are not logged in.";

                return RedirectToAction(
                    "Login",
                    "Login");
            }

            if (!ModelState.IsValid)
            {
                await PopulateAddUserFormDataAsync(token);
                return View(model);
            }

            model.Username = model.Username.Trim();

            try
            {
                var result =
                    await _userService.AddUserAsync(
                        model,
                        token);

                if (result.Success)
                {
                    TempData["SuccessMessage"] =
                        "User added successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] =
                        result.Message;
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] =
                    "Failed to add user: " + ex.Message;
            }

            return RedirectToAction("AddUser");
        }

        private async Task PopulateAddUserFormDataAsync(string token)
        {
            ViewBag.Roles = await _roleService.GetRolesAsync(token);
            ViewBag.Users = await _userService.GetAllUsersAsync(token);

            var role = HttpContext.Session.GetString("Role");
            var username = HttpContext.Session.GetString("Username");

            ViewData["UsernamePrefix"] =
                string.Equals(role, "Company", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(username)
                    ? $"{username}_"
                    : string.Empty;
        }

        // GET: /User/ListUser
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

        // GET: /User/EditUser/{id}
        [HttpGet]
        public async Task<IActionResult> EditUser(Guid id)
        {
            var token = HttpContext.Session.GetString("AccessToken");
            if (string.IsNullOrEmpty(token))
                return RedirectToAction("Login", "Login");

            var user = await _userService.GetUserByIdAsync(id, token);
            if (user == null) return NotFound();

            var allUsers = await _userService.GetAllUsersAsync(token);

            ViewBag.Roles = await _roleService.GetRolesAsync(token);
            ViewBag.Users = allUsers.Where(u => u.Id != id).ToList();

            var parent = user.HierarchyId == null
                ? null
                : allUsers.FirstOrDefault(u => u.Id == user.HierarchyId);

            var model = new UpdateUserViewModel
            {
                Id = user.Id,
                Username = user.Username,
                RoleName = user.Role,
                HierarchyUsername = parent?.Username
            };

            return View("~/Views/User/EditUser.cshtml", model);
        }

        // POST: /User/EditUser
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(
            UpdateUserViewModel model)
        {
            var token =
                HttpContext.Session.GetString("AccessToken");

            if (string.IsNullOrEmpty(token))
            {
                return RedirectToAction(
                    "Login",
                    "Login");
            }

            // Convert empty hierarchy to null
            if (string.IsNullOrWhiteSpace(model.HierarchyUsername))
            {
                model.HierarchyUsername = null;
            }

            // Load roles again if validation fails
            if (!ModelState.IsValid)
            {
                var roles =
                    await _roleService.GetRolesAsync(token);

                ViewBag.Roles = roles;

                return View(
                    "~/Views/User/EditUser.cshtml",
                    model);
            }

            try
            {
                var result =
                    await _userService.UpdateUserAsync(
                        model,
                        token);

                if (!result.Success)
                {
                    ModelState.AddModelError("", result.Message);   // was: "Failed to update user."


                    var roles =
                        await _roleService.GetRolesAsync(token);

                    ViewBag.Roles = roles;

                    return View(
                        "~/Views/User/EditUser.cshtml",
                        model);
                }

                TempData["SuccessMessage"] =
                    "User updated successfully.";

                return RedirectToAction(
                    "EditUser",
                    "User",
                    new { id = model.Id });
            }
            catch (Exception ex)
            {

                ModelState.AddModelError(
                    "",
                    "Failed to update user: " + ex.Message);

                var roles =
                    await _roleService.GetRolesAsync(token);

                ViewBag.Roles = roles;

                return View(
                    "~/Views/User/EditUser.cshtml",
                    model);
            }
        }

        // POST: /User/DeleteUser
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(Guid id)
        {
            var token =
                HttpContext.Session.GetString("AccessToken");

            if (string.IsNullOrEmpty(token))
            {
                return RedirectToAction(
                    "Login",
                    "Login");
            }

            var result =
                await _userService.DeleteUserAsync(
                    id,
                    token);

            if (result)
            {
                TempData["SuccessMessage"] =
                    "User deleted successfully.";
            }
            else
            {
                TempData["ErrorMessage"] =
                    "Failed to delete user.";
            }

            return RedirectToAction(
                "ListUser",
                "User");
        }
    }
}