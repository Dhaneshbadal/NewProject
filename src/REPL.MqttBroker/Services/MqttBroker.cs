using Microsoft.Extensions.Options;
using MqttBroker.Options;
using MQTTnet.Server;

namespace MqttBroker.Services;

public class MqttBroker : IMqttBroker
{
    private readonly MqttServer _server;
    private readonly MqttBrokerOptions _options;
    private readonly ILogger<MqttBroker> _logger;

    public MqttBroker(IOptions<MqttBrokerOptions> options, MqttServer server, ILogger<MqttBroker> logger)
    {
        _server = server;
        _options = options.Value;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await _server.StartAsync();

        _logger.LogInformation(
            $"MQTT broker started on port {_options.Port}. " +
            $"TLS={_options.UseTls}");
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await _server.StopAsync();

        _logger.LogInformation("MQTT broker stopped.");
    }
}