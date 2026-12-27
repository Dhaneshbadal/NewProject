namespace MqttBroker.Options;

public sealed class MqttPublisherOptions
{
    public const string SectionName = "MqttPublisher";
    public const string RoleName = "MqttPublisher";

    public string ClientId { get; set; } = "repl-api-command-publisher";

    public string Host { get; set; } = "127.0.0.1";
}
