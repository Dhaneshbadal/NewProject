namespace REPL.Application.Auth.Login;

public sealed record LoginResult(
    string AccessToken,
    Guid UserId,
    string Username,
    string Role
);