using REPL.Domain.Entities;

namespace MqttBroker.Services;

public interface IAuthenticationService
{
    Task<User?> AuthenticateAsync(
        string? username,
        string? password,
        string clientId);

    Task<User?> GetUserAsync(
        string username);
}