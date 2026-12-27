using FrontendMqttnet.Services;
using FrontendMqttnet.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace FrontendMqttnet.Controllers
{
    public class RoleAclController : Controller
    {
        private readonly RoleAclService _roleAclService;
        private readonly RoleService _roleService;

        public RoleAclController(
            RoleAclService roleAclService,
            RoleService roleService)
        {
            _roleAclService = roleAclService;
            _roleService = roleService;
        }

        [HttpGet]
        public async Task<IActionResult> AddRoleAcl()
        {
            var token =
                HttpContext.Session.GetString("AccessToken");

            if (string.IsNullOrEmpty(token))
            {
                return RedirectToAction(
                    "Login",
                    "Login");
            }

            var roles =
                await _roleService.GetRolesAsync(token);

            ViewBag.Roles = roles;

            return View(
                new AddRoleAclViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddRoleAcl(
            AddRoleAclViewModel model)
        {
            var token =
                HttpContext.Session.GetString("AccessToken");

            if (string.IsNullOrEmpty(token))
            {
                return RedirectToAction(
                    "Login",
                    "Login");
            }

            if (!ModelState.IsValid)
            {
                var roles =
                    await _roleService.GetRolesAsync(token);

                ViewBag.Roles = roles;

                return View(model);
            }

            var result =
                await _roleAclService.CreateRoleAclAsync(
                    model,
                    token);

            if (result.IsSuccess)
            {
                TempData["SuccessMessage"] =
                    "Role ACL created successfully.";

                return RedirectToAction(
                    "AddRoleACL",
                    new
                    {
                        roleId = model.RoleId
                    });
            }

            ModelState.AddModelError(
                string.Empty,
                result.Message);

            var roleList =
                await _roleService.GetRolesAsync(token);

            ViewBag.Roles = roleList;

            return View(model);
        }
        [HttpGet]
        public async Task<IActionResult> RoleAclList(Guid? roleId)
        {
            var token =
                HttpContext.Session.GetString("AccessToken");

            if (string.IsNullOrEmpty(token))
            {
                return RedirectToAction(
                    "Login",
                    "Login");
            }

            // Get roles
            var roles =
                await _roleService.GetRolesAsync(token);

            ViewBag.Roles = roles;

            // No role selected
            if (!roleId.HasValue || roleId == Guid.Empty)
            {
                ViewBag.RoleId = null;

                return View(
                    new List<RoleAclResponse>());
            }

            // Get ACLs for selected role
            var acls =
                await _roleAclService.GetRoleAclsAsync(
                    roleId.Value,
                    token);

            ViewBag.RoleId = roleId.Value;

            return View(acls);
        }
        


        [HttpGet]
        public async Task<IActionResult> EditRoleAcl(
    Guid aclId,
    Guid roleId)
        {
            var token =
                HttpContext.Session.GetString("AccessToken");

            if (string.IsNullOrEmpty(token))
            {
                return RedirectToAction(
                    "Login",
                    "Login");
            }

            var acls =
                await _roleAclService.GetRoleAclsAsync(
                    roleId,
                    token);

            var acl =
                acls.FirstOrDefault(x => x.Id == aclId);

            if (acl == null)
            {
                TempData["ErrorMessage"] =
                    "Role ACL not found.";

                return RedirectToAction(
                    "RoleAclList",
                    new
                    {
                        roleId = roleId
                    });
            }

            var roles =
                await _roleService.GetRolesAsync(token);

            ViewBag.Roles = roles;

            var model = new EditRoleAclViewModel
            {
                Id = acl.Id,
                RoleId = acl.RoleId,
                Topic = acl.Topic,
                Access = acl.Access
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditRoleAcl(
    EditRoleAclViewModel model)
        {
            var token =
                HttpContext.Session.GetString("AccessToken");

            if (string.IsNullOrEmpty(token))
            {
                return RedirectToAction(
                    "Login",
                    "Login");
            }

            if (!ModelState.IsValid)
            {
                var roles =
                    await _roleService.GetRolesAsync(token);

                ViewBag.Roles = roles;

                return View(model);
            }

            var result =
                await _roleAclService.UpdateRoleAclAsync(
                    model,
                    token);

            if (result.IsSuccess)
            {
                TempData["SuccessMessage"] =
                    "Role ACL updated successfully.";

                return RedirectToAction(
                    "RoleAclList",
                    new
                    {
                        roleId = model.RoleId
                    });
            }

            ModelState.AddModelError(
                string.Empty,
                result.Message);

            var roleList =
                await _roleService.GetRolesAsync(token);

            ViewBag.Roles = roleList;

            return View(model);
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteRoleAcl(
    Guid id,
    Guid roleId)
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
                await _roleAclService.DeleteRoleAclAsync(
                    id,
                    token);

            if (result.IsSuccess)
            {
                TempData["SuccessMessage"] =
                    "Role ACL deleted successfully.";
            }
            else
            {
                TempData["ErrorMessage"] =
                    result.Message;
            }

            return RedirectToAction(
                "RoleAclList",
                new
                {
                    roleId = roleId
                });
        }
    }
}