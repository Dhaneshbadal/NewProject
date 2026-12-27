namespace FrontendMqttnet.ViewModels
{
    public class ClientResponse
    {
        public string ClientId { get; set; } = string.Empty;

        public string? Username { get; set; }

        public DateTime ConnectedAt { get; set; }
    }
}