using MqttBroker.Services;
using REPL.Application.Common.Messaging;
namespace REPL.Api.Services;

public class MqttBrokerHostedService : IHostedService
{
    private readonly IMqttBroker _mqttBroker;

    public MqttBrokerHostedService(IMqttBroker mqttBroker, IAuthenticationService authenticationService, IACLService aclService, IClientConnectionManager connectionManager)
    {
        _mqttBroker = mqttBroker;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        return _mqttBroker.StartAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return _mqttBroker.StopAsync(cancellationToken);
    }
}