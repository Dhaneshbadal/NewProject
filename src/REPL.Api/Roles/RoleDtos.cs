namespace REPL.Api.Roles;

public sealed record CreateRoleRequest(
    string Name,
    string? Description);

public sealed record UpdateRoleRequest(
    string Name,
    string? Description);

public sealed record RoleResponse(
    Guid Id,
    string Name,
    string? Description);