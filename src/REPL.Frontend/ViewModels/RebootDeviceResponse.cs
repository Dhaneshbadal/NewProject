namespace FrontendMqttnet.ViewModels;

public sealed class RebootDeviceResponse
{
    public string RequestId { get; set; } = string.Empty;

    public bool Success { get; set; }

    public string? Message { get; set; }
}
