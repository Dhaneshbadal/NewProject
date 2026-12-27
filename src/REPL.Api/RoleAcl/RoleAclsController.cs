using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using REPL.Application.RoleAcls;

namespace REPL.Api.RoleAcls;

[ApiController]
[Route("api")]
[Authorize(Roles = "Admin")]
public sealed class RoleAclsController : ControllerBase
{
    private readonly IRoleAclService _roleAclService;

    public RoleAclsController(
        IRoleAclService roleAclService)
    {
        _roleAclService = roleAclService;
    }

    [HttpGet("roles/{roleId:guid}/acl")]
    public async Task<ActionResult<IReadOnlyList<RoleAclResponse>>> GetByRole(
        Guid roleId,
        CancellationToken cancellationToken)
    {
        try
        {
            var acls =
                await _roleAclService.GetByRoleIdAsync(
                    roleId,
                    cancellationToken);

            var response = acls
                .Select(acl => new RoleAclResponse(
                    acl.Id,
                    acl.RoleId,
                    acl.Topic,
                    acl.Access))
                .ToList();

            return Ok(response);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new
            {
                message = ex.Message
            });
        }
    }

    [HttpPost("roles/{roleId:guid}/acl")]
    public async Task<ActionResult<RoleAclResponse>> Create(
        Guid roleId,
        CreateRoleAclRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var roleAcl =
                await _roleAclService.CreateAsync(
                    roleId,
                    request.Topic,
                    request.Access,
                    cancellationToken);

            var response = new RoleAclResponse(
                roleAcl.Id,
                roleAcl.RoleId,
                roleAcl.Topic,
                roleAcl.Access);

            return Created(
                $"/api/role-acl/{roleAcl.Id}",
                response);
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

    [HttpPut("role-acl/{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateRoleAclRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            await _roleAclService.UpdateAsync(
                id,
                request.Topic,
                request.Access,
                cancellationToken);

            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            if (ex.Message == "Role ACL not found.")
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

    [HttpDelete("role-acl/{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            await _roleAclService.DeleteAsync(
                id,
                cancellationToken);

            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new
            {
                message = ex.Message
            });
        }
    }
}