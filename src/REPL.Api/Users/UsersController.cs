using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using REPL.Application.Users;

namespace REPL.Api.Users;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin,Company")]
public sealed class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(
        IUserService userService)
    {
        _userService = userService;
    }

    private Guid CurrentUserId
    {
        get
        {
            var value =
                User.FindFirstValue(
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
    public async Task<ActionResult<IReadOnlyList<UserResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        try
        {
            var users =
                await _userService.GetAllAsync(
                    CurrentUserId,
                    cancellationToken);
            if (users is null || !users.Any())
            {
                return NotFound(new
                {
                    message = "No users found."
                });
            }
            var response = users
                .Select(user => new UserResponse(
                    user.Id,
                    user.Username,
                    user.Role.Name,
                    user.HierarchyId,
                    user.CreatedAt))
                .ToList();

            return Ok(response);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UserResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            var user =
                await _userService.GetByIdAsync(
                    CurrentUserId,
                    id,
                    cancellationToken);

            if (user is null)
            {
                return NotFound(new
                {
                    message = "User not found."
                });
            }

            var response = new UserResponse(
                user.Id,
                user.Username,
                user.Role.Name,
                user.HierarchyId,
                user.CreatedAt);

            return Ok(response);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpPost]
    public async Task<ActionResult<UserResponse>> Create(
        CreateUserRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var user =
                await _userService.CreateAsync(
                    CurrentUserId,
                    request.Username,
                    request.Password,
                    request.RoleName,
                    request.HierarchyUsername,
                    cancellationToken);

            var response = new UserResponse(
                user.Id,
                user.Username,
                user.Role.Name,
                user.HierarchyId,
                user.CreatedAt);

            return Created(
                $"/api/users/{user.Id}",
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
        UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            await _userService.UpdateAsync(
                CurrentUserId,
                id,
                request.Username,
                request.Password,
                request.RoleName,
                request.HierarchyUsername,
                cancellationToken);

            return NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            if (ex.Message == "User not found.")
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
            await _userService.DeleteAsync(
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
            if (ex.Message == "User not found.")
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