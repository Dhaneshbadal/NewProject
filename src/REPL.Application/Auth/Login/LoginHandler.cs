using REPL.Application.Common.Security;
using REPL.Application.Users;

namespace REPL.Application.Auth.Login;

public sealed class LoginHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;

    public LoginHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        ITokenService tokenService)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    public async Task<LoginResult> HandleAsync(
        LoginCommand command,
        CancellationToken cancellationToken = default)
    {
        var user =
            await _userRepository.GetByUsernameAsync(
                command.Username,
                cancellationToken);

        if (user is null)
        {
            throw new UnauthorizedAccessException(
                "Invalid username or password.");
        }

        var passwordValid =
            _passwordHasher.Verify(
                command.Password,
                user.PasswordHash);

        if (!passwordValid)
        {
            throw new UnauthorizedAccessException(
                "Invalid username or password.");
        }

        var token =
            _tokenService.CreateToken(
                user.Id,
                user.Username,
                user.Role.Name);

        return new LoginResult(
            token,
            user.Id,
            user.Username,
            user.Role.Name);
    }
}