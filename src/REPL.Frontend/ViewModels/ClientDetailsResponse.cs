namespace FrontendMqttnet.ViewModels
{
    public class ClientDetailsResponse
    {
        public string ClientId { get; set; } = string.Empty;

        public string? Username { get; set; }

        public DateTime ConnectedAt { get; set; }

        public string? RemoteEndpoint { get; set; }

        public string ProtocolVersion { get; set; } = string.Empty;

        public long BytesReceived { get; set; }

        public long BytesSent { get; set; }

        public long ReceivedPackets { get; set; }

        public long SentPackets { get; set; }

        public long ReceivedApplicationMessages { get; set; }

        public long SentApplicationMessages { get; set; }

        public DateTime? LastPacketReceived { get; set; }

        public DateTime? LastPacketSent { get; set; }

        public DateTime? LastNonKeepAlivePacketReceived { get; set; }
    }
}