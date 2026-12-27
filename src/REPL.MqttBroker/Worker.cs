using MqttBroker.Services;

namespace MqttBroker;

public class Worker : BackgroundService
{
    private readonly IMqttBroker _mqttBroker;

    public Worker(IMqttBroker mqttBroker, IAuthenticationService authenticationService, IACLService aclService)
    {
        _mqttBroker = mqttBroker;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        await _mqttBroker.StartAsync(stoppingToken);

        try
        {
            await Task.Delay(
                Timeout.Infinite,
                stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // Application is shutting down.
        }

        await _mqttBroker.StopAsync(
            CancellationToken.None);
    }
}