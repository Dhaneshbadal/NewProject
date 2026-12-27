namespace REPL.Application.Common.Messaging;

public interface IClientConnectionManager
{
    // Task<IReadOnlyList<ConnectedClientInfo>> GetConnectedClientsAsync();

    // Task<ConnectedClientInfo?> GetConnectedClientAsync(
    //     string clientId);
    Task DisconnectUserAsync(string username);

    Task DisconnectUsersAsync(IEnumerable<string> usernames);

    Task DisconnectUsersByRoleAsync(Guid roleId);

    Task<IReadOnlyList<ClientSummary>> GetConnectedClientsAsync(
        CancellationToken cancellationToken = default);

    Task<ClientDetails?> GetConnectedClientAsync(
        string clientId,
        CancellationToken cancellationToken = default);
}