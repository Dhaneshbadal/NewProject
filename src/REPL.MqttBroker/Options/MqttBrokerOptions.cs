namespace MqttBroker.Options;

public class MqttBrokerOptions
{
    public bool UseTls { get; set; }

    public int Port { get; set; } = 1883;

    public string CertificatePath { get; set; } = string.Empty;

    public string PrivateKeyPath { get; set; } = string.Empty;

    public string CertificatePfxPath { get; set; } = string.Empty;

    public string CertificatePassword { get; set; } = string.Empty;
}