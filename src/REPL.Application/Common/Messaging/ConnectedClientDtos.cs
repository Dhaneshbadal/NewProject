namespace REPL.Application.Common.Messaging;

public sealed record ClientSummary(
    string ClientId,
    string? Username,
    DateTime ConnectedAt);

public sealed record ClientDetails(
    string ClientId,
    string? Username,
    DateTime ConnectedAt,
    string? RemoteEndpoint,
    string ProtocolVersion,
    long BytesReceived,
    long BytesSent,
    long ReceivedPackets,
    long SentPackets,
    long ReceivedApplicationMessages,
    long SentApplicationMessages,
    DateTime LastPacketReceived,
    DateTime LastPacketSent,
    DateTime LastNonKeepAlivePacketReceived);