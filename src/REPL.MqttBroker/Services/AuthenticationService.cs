using MQTTnet.Protocol;
using MQTTnet.Server;
using REPL.Application.Common.Security;
using REPL.Application.Users;
using REPL.Domain.Entities;

namespace MqttBroker.Services;

public sealed class AuthenticationService : IAuthenticationService
{
    private readonly MqttServer _server;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AuthenticationService> _logger;

    public AuthenticationService(
        MqttServer server,
        IServiceScopeFactory scopeFactory,
        ILogger<AuthenticationService> logger)
    {
        _server = server;
        _scopeFactory = scopeFactory;
        _logger = logger;

        _server.ValidatingConnectionAsync +=
            ValidateConnectionAsync;
    }

    private async Task ValidateConnectionAsync(
        ValidatingConnectionEventArgs args)
    {
        var user =
            await AuthenticateAsync(
                args.UserName,
                args.Password,
                args.ClientId);

        if (user is not null)
        {
            args.ReasonCode =
                MqttConnectReasonCode.Success;
        }
        else
        {
            args.ReasonCode =
                MqttConnectReasonCode.BadUserNameOrPassword;
        }
    }

    public async Task<User?> AuthenticateAsync(
        string? username,
        string? password,
        string clientId)
    {
        if (string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password))
        {
            return null;
        }

        using var scope =
            _scopeFactory.CreateScope();

        var userRepository =
            scope.ServiceProvider
                .GetRequiredService<IUserRepository>();

        var passwordHasher =
            scope.ServiceProvider
                .GetRequiredService<IPasswordHasher>();

        var user =
            await userRepository.GetByUsernameAsync(
                username);

        if (user is null)
        {
            _logger.LogWarning(
                "MQTT authentication failed for username {Username}.",
                username);

            return null;
        }

        var valid =
            passwordHasher.Verify(
                password,
                user.PasswordHash);

        if (!valid)
        {
            _logger.LogWarning(
                "MQTT authentication failed for username {Username}.",
                username);

            return null;
        }

        _logger.LogInformation(
            "MQTT user {Username} authenticated successfully. ClientId={ClientId}",
            username,
            clientId);

        return user;
    }

    public async Task<User?> GetUserAsync(
        string username)
    {
        using var scope =
            _scopeFactory.CreateScope();

        var userRepository =
            scope.ServiceProvider
                .GetRequiredService<IUserRepository>();

        return await userRepository.GetByUsernameAsync(
            username);
    }
}