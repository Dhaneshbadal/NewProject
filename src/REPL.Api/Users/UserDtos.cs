namespace REPL.Api.Users;

public sealed record CreateUserRequest(
    string Username,
    string Password,
    string RoleName,
    string? HierarchyUsername);

public sealed record UpdateUserRequest(
    string Username,
    string? Password,
    string RoleName,
    string? HierarchyUsername);

public sealed record UserResponse(
    Guid Id,
    string Username,
    string RoleName,
    Guid? HierarchyId,
    DateTime CreatedAt);