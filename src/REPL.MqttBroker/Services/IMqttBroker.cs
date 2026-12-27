namespace MqttBroker.Services;

public interface IMqttBroker
{
    Task StartAsync(CancellationToken cancellationToken);

    Task StopAsync(CancellationToken cancellationToken);
}