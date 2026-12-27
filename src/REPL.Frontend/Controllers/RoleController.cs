using FrontendMqttnet.Services;
using FrontendMqttnet.ViewModels;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace FrontendMqttnet.Controllers
{
    public class RoleController : Controller
    {
        private readonly RoleService _roleService;

        public RoleController(RoleService roleService)
        {
            _roleService = roleService;
        }

        // =========================
        // ADD ROLE - GET
        // =========================

        [HttpGet]
        public IActionResult AddRole()
        {
            return View();
        }

        // =========================
        // ADD ROLE - POST
        // =========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddRole(
            AddRoleViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var token =
                HttpContext.Session.GetString("AccessToken");

            var response =
                await _roleService.CreateRoleAsync(
                    model,
                    token!);

            if (!response.IsSuccessStatusCode)
            {
                var error =
                    await response.Content.ReadAsStringAsync();

                ModelState.AddModelError(
                    "",
                    error);

                return View(model);
            }

            TempData["SuccessMessage"] =
                "Role created successfully.";

            return RedirectToAction("AddRole");
        }

        // =========================
        // ROLE LIST
        // =========================

        [HttpGet]
        public async Task<IActionResult> RoleList()
        {
            var token =
                HttpContext.Session.GetString("AccessToken");

            if (string.IsNullOrEmpty(token))
                return RedirectToAction("Login", "Login");

            var roles =
                await _roleService.GetRolesAsync(token);

            return View(roles);
        }

        // =========================
        // EDIT ROLE - GET
        // =========================

        [HttpGet]
        public async Task<IActionResult> EditRole(Guid id)
        {
            var token =
                HttpContext.Session.GetString("AccessToken");

            if (string.IsNullOrEmpty(token))
                return RedirectToAction("Login", "Login");

            var role =
                await _roleService.GetRoleByIdAsync(
                    id,
                    token);

            if (role == null)
                return NotFound();

            var model = new UpdateRoleViewModel
            {
                RoleId = role.Id,
                Name = role.Name,
                Description = role.Description
            };

            return View(
                "~/Views/Role/EditRole.cshtml",
                model);
        }

        // =========================
        // EDIT ROLE - POST
        // =========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditRole(
            UpdateRoleViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(
                    "~/Views/Role/EditRole.cshtml",
                    model);
            }

            var token =
                HttpContext.Session.GetString("AccessToken");

            if (string.IsNullOrEmpty(token))
                return RedirectToAction("Login", "Login");

            var success =
                await _roleService.UpdateRoleAsync(
                    model,
                    token);

            if (!success)
            {
                ModelState.AddModelError(
                    "",
                    "Failed to update role.");

                return View(
                    "~/Views/Role/EditRole.cshtml",
                    model);
            }

            TempData["SuccessMessage"] =
                "Role updated successfully.";

            return RedirectToAction("RoleList");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteRole(Guid id)
        {
            var token =
                HttpContext.Session.GetString("AccessToken");

            if (string.IsNullOrEmpty(token))
                return RedirectToAction("Login", "Login");

            var response =
                await _roleService.DeleteRoleAsync(
                    id,
                    token);

            if (response.IsSuccessStatusCode)
            {
                TempData["SuccessMessage"] =
                    "Role deleted successfully.";

                return RedirectToAction("RoleList");
            }

            TempData["ErrorMessage"] =
                await GetDeleteErrorMessageAsync(response);

            return RedirectToAction("RoleList");
        }

        private static async Task<string> GetDeleteErrorMessageAsync(
            HttpResponseMessage response)
        {
            var responseBody =
                await response.Content.ReadAsStringAsync();

            try
            {
                using var document = JsonDocument.Parse(responseBody);

                if (document.RootElement.TryGetProperty(
                        "message",
                        out var message) &&
                    message.ValueKind == JsonValueKind.String)
                {
                    return message.GetString()
                        ?? "The role could not be deleted.";
                }
            }
            catch (JsonException)
            {
                // Non-JSON API responses are handled by the fallback below.
            }

            return $"The role could not be deleted (HTTP {(int)response.StatusCode}).";
        }
    }
}