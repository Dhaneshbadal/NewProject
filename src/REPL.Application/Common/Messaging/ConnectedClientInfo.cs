namespace REPL.Application.Common.Messaging;

public sealed record ConnectedClientInfo(
    string ClientId,
    string? Username,
    DateTime ConnectedAt);