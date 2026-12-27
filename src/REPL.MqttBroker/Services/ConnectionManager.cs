using System.Collections.Concurrent;
using MQTTnet.Server;
using REPL.Application.Common.Messaging;
using REPL.Application.Users;

namespace MqttBroker.Services;

public sealed class ConnectionManager : IClientConnectionManager
{
    private readonly MqttServer _server;
    private readonly ILogger<ConnectionManager> _logger;

    private readonly ConcurrentDictionary<string, ConnectedClientInfo> _connections = new();
    
    private readonly IServiceScopeFactory _scopeFactory;

    public ConnectionManager(
        MqttServer server,
        IServiceScopeFactory scopeFactory,
        ILogger<ConnectionManager> logger)
    {
        _server = server;
        _scopeFactory = scopeFactory;
        _logger = logger;

        _server.ClientConnectedAsync += OnClientConnectedAsync;
        _server.ClientDisconnectedAsync += OnClientDisconnectedAsync;


    }

    private Task OnClientConnectedAsync(
        ClientConnectedEventArgs args)
    {
        return AddConnectionAsync(
            args.ClientId,
            args.UserName);
    }

    private Task OnClientDisconnectedAsync(
        ClientDisconnectedEventArgs args)
    {
        return RemoveConnectionAsync(
            args.ClientId);
    }

    private Task AddConnectionAsync(
        string clientId,
        string? username)
    {
        var client = new ConnectedClientInfo(
            clientId,
            username,
            DateTime.UtcNow);

        _connections[clientId] = client;

        _logger.LogInformation(
            "MQTT client connected. ClientId={ClientId}, Username={Username}",
            clientId,
            username);

        return Task.CompletedTask;
    }

    public Task RemoveConnectionAsync(
        string clientId)
    {
        _connections.TryRemove(
            clientId,
            out _);

        _logger.LogInformation(
            "MQTT client disconnected. ClientId={ClientId}",
            clientId);

        return Task.CompletedTask;
    }

    public async Task DisconnectClientAsync(
        string clientId)
    {
        var client = (await _server.GetClientsAsync())
            .FirstOrDefault(x =>
                x.Id == clientId);

        if (client is null)
        {
            _logger.LogDebug(
                "MQTT client {ClientId} is not currently connected.",
                clientId);

            return;
        }

        _logger.LogInformation(
            "Disconnecting MQTT client {ClientId}.",
            clientId);

        await client.DisconnectAsync();
    }

    public async Task DisconnectUserAsync(string username)
    {
        var clients = _connections
            .Where(x =>
                string.Equals(
                    x.Value.Username,
                    username,
                    StringComparison.Ordinal))
            .Select(x => x.Key)
            .ToList();

        foreach (var clientId in clients)
        {
            await DisconnectClientAsync(clientId);
        }
    }

    public async Task DisconnectUsersAsync(IEnumerable<string> usernames)
    {
        var usernameSet =
            usernames.ToHashSet(
                StringComparer.Ordinal);

        var clients = _connections
            .Where(x =>
                x.Value.Username is not null &&
                usernameSet.Contains(
                    x.Value.Username))
            .Select(x => x.Key)
            .ToList();

        foreach (var clientId in clients)
        {
            await DisconnectClientAsync(clientId);
        }
    }

    public async Task DisconnectUsersByRoleAsync(
        Guid roleId)
    {
        using var scope =
            _scopeFactory.CreateScope();

        var userRepository =
            scope.ServiceProvider
                .GetRequiredService<IUserRepository>();

        var users =
            await userRepository.GetByRoleIdAsync(roleId);

        await DisconnectUsersAsync(
            users.Select(x => x.Username));
    }

    public async Task<IReadOnlyList<ClientSummary>>
        GetConnectedClientsAsync(
            CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var clients = await _server
            .GetClientsAsync();

        var result = clients
            .Select(client =>
            {
                _connections.TryGetValue(
                    client.Id,
                    out var connection);

                return new ClientSummary(
                    client.Id,
                    connection?.Username,
                    client.ConnectedTimestamp);
            })
            .ToList();

        return result;
    }

    public async Task<ClientDetails?>
        GetConnectedClientAsync(
            string clientId,
            CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(clientId);

        cancellationToken.ThrowIfCancellationRequested();

        var clients = await _server
            .GetClientsAsync();

        var client = clients.FirstOrDefault(
            x => x.Id == clientId);

        if (client is null)
        {
           return null;
        }

        _connections.TryGetValue(
            clientId,
            out var connection);

        return new ClientDetails(
            ClientId: client.Id,
            Username: connection?.Username,
            ConnectedAt: client.ConnectedTimestamp,
            RemoteEndpoint: client.RemoteEndPoint?.ToString(),
            ProtocolVersion: client.ProtocolVersion.ToString(),
            BytesReceived: client.BytesReceived,
            BytesSent: client.BytesSent,
            ReceivedPackets: client.ReceivedPacketsCount,
            SentPackets: client.SentPacketsCount,
            ReceivedApplicationMessages:
                client.ReceivedApplicationMessagesCount,
            SentApplicationMessages:
                client.SentApplicationMessagesCount,
            LastPacketReceived:
                client.LastPacketReceivedTimestamp,
            LastPacketSent:
                client.LastPacketSentTimestamp,
            LastNonKeepAlivePacketReceived:
                client.LastNonKeepAlivePacketReceivedTimestamp);
    }
}