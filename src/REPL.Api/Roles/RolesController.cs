using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using REPL.Application.Roles;

namespace REPL.Api.Roles;

[ApiController]
[Route("api/roles")]
[Authorize(Roles = "Admin,Company")]
public sealed class RolesController : ControllerBase
{
    private readonly IRoleService _roleService;

    public RolesController(IRoleService roleService)
    {
        _roleService = roleService;
    }

    private Guid CurrentUserId
    {
        get
        {
            var value = User.FindFirstValue(
                JwtRegisteredClaimNames.Sub);

            if (!Guid.TryParse(value, out var userId))
            {
                throw new UnauthorizedAccessException(
                    "User ID claim is missing.");
            }

            return userId;
        }
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RoleResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var roles = await _roleService.GetAllAsync(
            CurrentUserId,
            cancellationToken);

        var response = roles
            .Select(role => new RoleResponse(
                role.Id,
                role.Name,
                role.Description))
            .ToList();

        return Ok(response);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RoleResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            var role = await _roleService.GetByIdAsync(
                CurrentUserId,
                id,
                cancellationToken);

            if (role is null)
            {
                return NotFound(new
                {
                    message = "Role not found."
                });
            }

            var response = new RoleResponse(
                role.Id,
                role.Name,
                role.Description);

            return Ok(response);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpPost]
    public async Task<ActionResult<RoleResponse>> Create(
        CreateRoleRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var role = await _roleService.CreateAsync(
                CurrentUserId,
                request.Name,
                request.Description,
                cancellationToken);

            var response = new RoleResponse(
                role.Id,
                role.Name,
                role.Description);

            return Created(
                $"/api/roles/{role.Id}",
                response);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new
            {
                message = ex.Message
            });
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateRoleRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            await _roleService.UpdateAsync(
                CurrentUserId,
                id,
                request.Name,
                request.Description,
                cancellationToken);

            return NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            if (ex.Message == "Role not found.")
            {
                return NotFound(new
                {
                    message = ex.Message
                });
            }

            return Conflict(new
            {
                message = ex.Message
            });
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            await _roleService.DeleteAsync(
                CurrentUserId,
                id,
                cancellationToken);

            return NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            if (ex.Message == "Role not found.")
            {
                return NotFound(new
                {
                    message = ex.Message
                });
            }

            return Conflict(new
            {
                message = ex.Message
            });
        }
    }
}