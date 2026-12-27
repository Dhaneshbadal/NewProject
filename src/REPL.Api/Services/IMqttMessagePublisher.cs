using MQTTnet;

namespace REPL.Api.Services;

public interface IMqttMessagePublisher
{
    Task<MqttApplicationMessage> PublishAndWaitForResponseAsync(
        MqttApplicationMessage message,
        string responseTopic,
        Func<MqttApplicationMessage, bool> responseMatcher,
        TimeSpan timeout,
        CancellationToken cancellationToken);
}
