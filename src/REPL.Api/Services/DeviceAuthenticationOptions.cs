namespace REPL.Api.Services;

public sealed class DeviceAuthenticationOptions
{
    public const string SectionName = "DeviceAuthentication";

    public string ClientKey { get; set; } = string.Empty;

    public string MqttPassword { get; set; } = string.Empty;

    public string DeviceRoleName { get; set; } = string.Empty;

    public string Token { get; set; } = string.Empty;

    public string Ip { get; set; } = string.Empty;

    public string Host { get; set; } = string.Empty;

    public string ServerClientId { get; set; } = string.Empty;
}
