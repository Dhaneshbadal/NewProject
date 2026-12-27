namespace FrontendMqttnet.ViewModels;

public sealed class DeviceLockStatusResponse
{
    public string EmployeeNumberId { get; set; } = string.Empty;

    public bool IsLocked { get; set; }
}

public sealed class DeviceEmployeeCommandResponse
{
    public string RequestId { get; set; } = string.Empty;

    public bool Success { get; set; }

    public string? Message { get; set; }
}
