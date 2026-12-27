using Microsoft.Extensions.Options;
using System.Collections.Concurrent;
using MQTTnet;
using MQTTnet.Protocol;
using MqttBroker.Options;

namespace REPL.Api.Services;

public sealed class MqttPublisherService :
    IHostedService,
    IMqttMessagePublisher,
    IDisposable
{
    private readonly IMqttClient _client;
    private readonly MqttClientOptions _clientOptions;
    private readonly ILogger<MqttPublisherService> _logger;
    private readonly SemaphoreSlim _clientLock = new(1, 1);
    private readonly ConcurrentDictionary<string, TopicSubscription> _subscriptions =
        new(StringComparer.Ordinal);

    public MqttPublisherService(
        IOptions<MqttPublisherOptions> publisherOptions,
        IOptions<MqttBrokerOptions> brokerOptions,
        IConfiguration configuration,
        ILogger<MqttPublisherService> logger)
    {
        var publisher = publisherOptions.Value;
        var broker = brokerOptions.Value;
        var bootstrapUsername = configuration["BootstrapAdmin:Username"];
        var bootstrapPassword = configuration["BootstrapAdmin:Password"];
        var factory = new MqttClientFactory();

        _client = factory.CreateMqttClient();

        var optionsBuilder = new MqttClientOptionsBuilder()
            .WithClientId(publisher.ClientId)
            .WithTcpServer(publisher.Host, broker.Port)
            .WithCredentials(bootstrapUsername, bootstrapPassword);

        if (broker.UseTls)
        {
            optionsBuilder.WithTlsOptions(tlsOptions =>
            {
                tlsOptions.UseTls();
            });
        }

        _clientOptions = optionsBuilder.Build();
        _logger = logger;
        _client.ApplicationMessageReceivedAsync +=
            OnApplicationMessageReceivedAsync;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await _client.ConnectAsync(_clientOptions, cancellationToken);

        _logger.LogInformation(
            "MQTT command publisher connected with client ID {ClientId}.",
            _clientOptions.ClientId);
    }

    public async Task<MqttApplicationMessage> PublishAndWaitForResponseAsync(
        MqttApplicationMessage message,
        string responseTopic,
        Func<MqttApplicationMessage, bool> responseMatcher,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(responseTopic);
        ArgumentNullException.ThrowIfNull(responseMatcher);

        var waiter = new ResponseWaiter(
            responseTopic,
            responseMatcher);
        var waiterRegistered = false;

        await _clientLock.WaitAsync(cancellationToken);
        try
        {
            await EnsureConnectedAsync(cancellationToken);

            var isNewSubscription =
                !_subscriptions.TryGetValue(
                    responseTopic,
                    out var subscription);

            if (isNewSubscription)
            {
                subscription = new TopicSubscription();
                _subscriptions[responseTopic] = subscription;
            }

            subscription!.Add(waiter);
            waiterRegistered = true;

            if (isNewSubscription)
            {
                await SubscribeAsync(
                    responseTopic,
                    cancellationToken);
            }

            var publishResult = await _client.PublishAsync(
                message,
                cancellationToken);

            if (!publishResult.IsSuccess)
            {
                throw new InvalidOperationException(
                    $"The MQTT broker rejected publishing to topic '{message.Topic}' with reason {publishResult.ReasonCode}.");
            }
        }
        catch
        {
            if (waiterRegistered)
            {
                await RemoveWaiterLockedAsync(
                    waiter,
                    CancellationToken.None);
            }

            throw;
        }
        finally
        {
            _clientLock.Release();
        }

        try
        {
            return await waiter.Response.WaitAsync(
                timeout,
                cancellationToken);
        }
        finally
        {
            await RemoveWaiterAsync(
                waiter,
                CancellationToken.None);
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await _clientLock.WaitAsync(cancellationToken);
        try
        {
            if (_client.IsConnected)
            {
                await _client.DisconnectAsync(
                    cancellationToken: cancellationToken);
            }
        }
        finally
        {
            _clientLock.Release();
        }
    }

    public void Dispose()
    {
        _client.Dispose();
        _clientLock.Dispose();
    }

    private async Task EnsureConnectedAsync(
        CancellationToken cancellationToken)
    {
        if (_client.IsConnected)
        {
            return;
        }

        await _client.ConnectAsync(
            _clientOptions,
            cancellationToken);

        foreach (var topic in _subscriptions.Keys)
        {
            await SubscribeAsync(topic, cancellationToken);
        }
    }

    private Task OnApplicationMessageReceivedAsync(
        MqttApplicationMessageReceivedEventArgs args)
    {
        if (_subscriptions.TryGetValue(
                args.ApplicationMessage.Topic,
                out var subscription))
        {
            subscription.Dispatch(args.ApplicationMessage);
        }

        return Task.CompletedTask;
    }

    private async Task RemoveWaiterAsync(
        ResponseWaiter waiter,
        CancellationToken cancellationToken)
    {
        await _clientLock.WaitAsync(cancellationToken);
        try
        {
            await RemoveWaiterLockedAsync(
                waiter,
                cancellationToken);
        }
        finally
        {
            _clientLock.Release();
        }
    }

    private async Task RemoveWaiterLockedAsync(
        ResponseWaiter waiter,
        CancellationToken cancellationToken)
    {
        if (!_subscriptions.TryGetValue(
                waiter.Topic,
                out var subscription))
        {
            return;
        }

        subscription.Remove(waiter);
        if (subscription.Count != 0)
        {
            return;
        }

        _subscriptions.TryRemove(waiter.Topic, out _);

        if (_client.IsConnected)
        {
            await _client.UnsubscribeAsync(
                new MqttClientUnsubscribeOptionsBuilder()
                    .WithTopicFilter(waiter.Topic)
                    .Build(),
                cancellationToken);
        }
    }

    private async Task SubscribeAsync(
        string topic,
        CancellationToken cancellationToken)
    {
        var result = await _client.SubscribeAsync(
            new MqttTopicFilterBuilder()
                .WithTopic(topic)
                .WithQualityOfServiceLevel(
                    MqttQualityOfServiceLevel.AtLeastOnce)
                .Build(),
            cancellationToken);

        if (result.Items.Count == 0 ||
            result.Items.Any(item =>
                item.ResultCode is not
                    (MqttClientSubscribeResultCode.GrantedQoS0 or
                     MqttClientSubscribeResultCode.GrantedQoS1 or
                     MqttClientSubscribeResultCode.GrantedQoS2)))
        {
            throw new UnauthorizedAccessException(
                $"The MQTT publisher is not authorized to subscribe to response topic '{topic}'.");
        }
    }

    private sealed class TopicSubscription
    {
        private readonly ConcurrentDictionary<Guid, ResponseWaiter> _waiters =
            new();

        public int Count => _waiters.Count;

        public void Add(ResponseWaiter waiter)
        {
            _waiters[waiter.Id] = waiter;
        }

        public void Remove(ResponseWaiter waiter)
        {
            _waiters.TryRemove(waiter.Id, out _);
        }

        public void Dispatch(MqttApplicationMessage message)
        {
            foreach (var waiter in _waiters.Values)
            {
                waiter.TryComplete(message);
            }
        }
    }

    private sealed class ResponseWaiter
    {
        private readonly Func<MqttApplicationMessage, bool> _responseMatcher;
        private readonly TaskCompletionSource<MqttApplicationMessage> _completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public ResponseWaiter(
            string topic,
            Func<MqttApplicationMessage, bool> responseMatcher)
        {
            Topic = topic;
            _responseMatcher = responseMatcher;
        }

        public Guid Id { get; } = Guid.NewGuid();

        public string Topic { get; }

        public Task<MqttApplicationMessage> Response =>
            _completion.Task;

        public void TryComplete(MqttApplicationMessage message)
        {
            if (_responseMatcher(message))
            {
                _completion.TrySetResult(message);
            }
        }
    }
}
