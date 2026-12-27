using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using MQTTnet;
using MQTTnet.Protocol;
using MqttBroker.Services;
using REPL.Application.Common.Messaging;

namespace REPL.Api.Services;

public sealed class DeviceCommandService : IDeviceCommandService
{
    private static readonly TimeSpan ResponseTimeout =
        TimeSpan.FromSeconds(20);

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly IMqttMessagePublisher _publisher;
    private readonly IClientConnectionManager _connectionManager;
    private readonly IAuthenticationService _authenticationService;
    private readonly ITopicTemplateResolver _topicTemplateResolver;
    private readonly DeviceAuthenticationOptions _deviceOptions;
    private readonly DeviceEmployeeOptions _employeeOptions;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<DeviceCommandService> _logger;

    public DeviceCommandService(
        IMqttMessagePublisher publisher,
        IClientConnectionManager connectionManager,
        IAuthenticationService authenticationService,
        ITopicTemplateResolver topicTemplateResolver,
        IOptions<DeviceAuthenticationOptions> deviceOptions,
        IOptions<DeviceEmployeeOptions> employeeOptions,
        IWebHostEnvironment environment,
        ILogger<DeviceCommandService> logger)
    {
        _publisher = publisher;
        _connectionManager = connectionManager;
        _authenticationService = authenticationService;
        _topicTemplateResolver = topicTemplateResolver;
        _deviceOptions = deviceOptions.Value;
        _employeeOptions = employeeOptions.Value;
        _environment = environment;
        _logger = logger;
    }

    public async Task<RebootDeviceResponse> RebootAsync(
        string clientId,
        CancellationToken cancellationToken)
    {
        var topics = await ResolveDeviceTopicsAsync(
            clientId,
            cancellationToken);
        var requestId = NewRequestId();
        using var data = JsonDocument.Parse("{}");

        var payload = JsonSerializer.Serialize(
            new RebootCommand(
                "reboot",
                requestId,
                data.RootElement.Clone()),
            JsonOptions);

        var message = BuildMessage(topics.OrderTopic, payload);

        try
        {
            var responseMessage =
                await _publisher.PublishAndWaitForResponseAsync(
                    message,
                    topics.ResultTopic,
                    response => IsMatchingRebootAcknowledgement(
                        response,
                        requestId,
                        topics.DeviceId),
                    ResponseTimeout,
                    cancellationToken);

            var acknowledgement =
                JsonSerializer.Deserialize<RebootAcknowledgement>(
                    Encoding.UTF8.GetString(responseMessage.Payload),
                    JsonOptions)
                ?? throw new InvalidOperationException(
                    "The device returned an empty reboot acknowledgement.");

            return new RebootDeviceResponse(
                acknowledgement.Log_id,
                acknowledgement.Code == 200,
                acknowledgement.Msg);
        }
        catch (TimeoutException exception)
        {
            throw new RebootConfirmationTimeoutException(
                clientId,
                exception);
        }
    }

    public async Task<DeviceRecoverResponse> RecoverAsync(
        string clientId,
        CancellationToken cancellationToken)
    {
        var topics = await ResolveDeviceTopicsAsync(
            clientId,
            cancellationToken);
        var requestId = NewRequestId();
        using var data = JsonDocument.Parse("{}");
        var payload = JsonSerializer.Serialize(
            new RecoverCommand(
                "recover",
                requestId,
                data.RootElement.Clone()),
            JsonOptions);
        var message = BuildMessage(topics.OrderTopic, payload);

        try
        {
            var responseMessage =
                await _publisher.PublishAndWaitForResponseAsync(
                    message,
                    topics.ResultTopic,
                    response => IsMatchingRecoverAcknowledgement(
                        response,
                        requestId,
                        topics.DeviceId),
                    ResponseTimeout,
                    cancellationToken);

            var acknowledgement =
                JsonSerializer.Deserialize<RecoverAcknowledgement>(
                    Encoding.UTF8.GetString(responseMessage.Payload),
                    JsonOptions)
                ?? throw new InvalidOperationException(
                    "The device returned an empty factory reset acknowledgement.");

            return new DeviceRecoverResponse(
                acknowledgement.Log_id,
                acknowledgement.Code == 200,
                acknowledgement.Msg);
        }
        catch (TimeoutException exception)
        {
            throw new DeviceCommandTimeoutException(
                clientId,
                "factory reset",
                exception);
        }
    }

    public async Task<DeviceLogResponse> GetLogAsync(
        string clientId,
        CancellationToken cancellationToken)
    {
        var topics = await ResolveDeviceTopicsAsync(
            clientId,
            cancellationToken);
        var requestId = NewRequestId();
        var payload = JsonSerializer.Serialize(
            new LogCommand(
                "log",
                requestId),
            JsonOptions);
        var message = BuildMessage(topics.OrderTopic, payload);

        try
        {
            var responseMessage =
                await _publisher.PublishAndWaitForResponseAsync(
                    message,
                    topics.ResultTopic,
                    response => IsMatchingLogResponse(
                        response,
                        requestId,
                        topics.DeviceId),
                    ResponseTimeout,
                    cancellationToken);

            var response =
                JsonSerializer.Deserialize<LogResponse>(
                    Encoding.UTF8.GetString(responseMessage.Payload),
                    JsonOptions)
                ?? throw new InvalidOperationException(
                    "The device returned an empty log response.");

            return new DeviceLogResponse(
                response.Log_id,
                response.Code == 200,
                response.Msg,
                response.Data.FileType,
                response.Data.Url);
        }
        catch (TimeoutException exception)
        {
            throw new DeviceCommandTimeoutException(
                clientId,
                "get log",
                exception);
        }
    }

    public async Task<DeviceFirmwareResponse> UpdateFirmwareAsync(
        string clientId,
        DeviceFirmwareUpdateRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(
            request.ParameterFirmwareMsg);
        ArgumentException.ThrowIfNullOrWhiteSpace(
            request.ParameterFirmwareMd5);

        if (!Uri.TryCreate(
                request.ParameterFirmwarePath,
                UriKind.Absolute,
                out var firmwareUri) ||
            firmwareUri.Scheme is not ("http" or "https"))
        {
            throw new ArgumentException(
                "The firmware path must be an absolute HTTP or HTTPS URL.",
                nameof(request));
        }

        var topics = await ResolveDeviceTopicsAsync(
            clientId,
            cancellationToken);
        var requestId = NewRequestId();
        var payload = JsonSerializer.Serialize(
            new FirmwareCommand(
                "firmware",
                requestId,
                new FirmwareCommandData(
                    request.ParameterFirmwareMsg,
                    request.ParameterFirmwarePath,
                    request.ParameterFirmwareMd5)),
            JsonOptions);
        var message = BuildMessage(topics.OrderTopic, payload);

        try
        {
            var responseMessage =
                await _publisher.PublishAndWaitForResponseAsync(
                    message,
                    topics.ResultTopic,
                    response => IsMatchingFirmwareAcknowledgement(
                        response,
                        requestId,
                        topics.DeviceId),
                    ResponseTimeout,
                    cancellationToken);

            var acknowledgement =
                JsonSerializer.Deserialize<FirmwareAcknowledgement>(
                    Encoding.UTF8.GetString(responseMessage.Payload),
                    JsonOptions)
                ?? throw new InvalidOperationException(
                    "The device returned an empty firmware update acknowledgement.");

            return new DeviceFirmwareResponse(
                acknowledgement.Log_id,
                acknowledgement.Code == 200,
                acknowledgement.Msg);
        }
        catch (TimeoutException exception)
        {
            throw new DeviceCommandTimeoutException(
                clientId,
                "firmware update",
                exception);
        }
    }

    public async Task<DeviceParametersResponse> GetParametersAsync(
        string clientId,
        CancellationToken cancellationToken)
    {
        var topics = await ResolveDeviceTopicsAsync(
            clientId,
            cancellationToken);
        var requestId = NewRequestId();
        using var data = JsonDocument.Parse("{}");
        var payload = JsonSerializer.Serialize(
            new ParameterGetCommand(
                "param_get",
                requestId,
                data.RootElement.Clone()),
            JsonOptions);
        var message = BuildMessage(topics.OrderTopic, payload);

        try
        {
            var responseMessage =
                await _publisher.PublishAndWaitForResponseAsync(
                    message,
                    topics.InfoTopic,
                    response => IsMatchingParameterGetResponse(
                        response,
                        requestId,
                        topics.DeviceId),
                    ResponseTimeout,
                    cancellationToken);

            var response =
                JsonSerializer.Deserialize<ParameterGetResponse>(
                    Encoding.UTF8.GetString(responseMessage.Payload),
                    JsonOptions)
                ?? throw new InvalidOperationException(
                    "The device returned an empty parameter get response.");

            return new DeviceParametersResponse(
                response.Log_id,
                response.Code is null or 200,
                response.Msg,
                response.Data);
        }
        catch (TimeoutException exception)
        {
            throw new DeviceCommandTimeoutException(
                clientId,
                "parameter get",
                exception);
        }
    }

    public async Task<DeviceParameterCommandResponse> SendParametersAsync(
        string clientId,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        if (data.ValueKind is not
            (JsonValueKind.Object or JsonValueKind.Undefined))
        {
            throw new InvalidOperationException(
                "Parameter data must be a JSON object.");
        }

        var current = await GetParametersAsync(
            clientId,
            cancellationToken);

        if (!current.Success)
        {
            throw new InvalidOperationException(
                current.Message ??
                "The device did not return the current parameter settings.");
        }

        var mergedData = data.ValueKind == JsonValueKind.Object
            ? MergeJsonObjects(
                current.Data,
                data)
            : current.Data.Clone();

        var topics = await ResolveDeviceTopicsAsync(
            clientId,
            cancellationToken);
        var requestId = NewRequestId();
        var payload = JsonSerializer.Serialize(
            new ParameterSendCommand(
                "param_send",
                requestId,
                mergedData),
            JsonOptions);
        var message = BuildMessage(topics.OrderTopic, payload);

        try
        {
            var responseMessage =
                await _publisher.PublishAndWaitForResponseAsync(
                    message,
                    topics.ResultTopic,
                    response => IsMatchingParameterSendAcknowledgement(
                        response,
                        requestId,
                        topics.DeviceId),
                    ResponseTimeout,
                    cancellationToken);

            var acknowledgement =
                JsonSerializer.Deserialize<ParameterSendAcknowledgement>(
                    Encoding.UTF8.GetString(responseMessage.Payload),
                    JsonOptions)
                ?? throw new InvalidOperationException(
                    "The device returned an empty parameter send acknowledgement.");

            return new DeviceParameterCommandResponse(
                acknowledgement.Log_id,
                acknowledgement.Code == 200,
                acknowledgement.Msg);
        }
        catch (TimeoutException exception)
        {
            throw new DeviceCommandTimeoutException(
                clientId,
                "parameter send",
                exception);
        }
    }

    public async Task<DeviceLockStatusResponse> GetLockStatusAsync(
        string clientId,
        CancellationToken cancellationToken)
    {
        var employeeStatus = await GetEmployeeStatusAsync(
            clientId,
            cancellationToken);

        return new DeviceLockStatusResponse(
            _employeeOptions.EmployeeNumberId,
            employeeStatus.IsLocked);
    }

    private async Task<DeviceEmployeeStatus> GetEmployeeStatusAsync(
        string clientId,
        CancellationToken cancellationToken)
    {
        var topics = await ResolveDeviceTopicsAsync(
            clientId,
            cancellationToken);
        var requestId = NewRequestId();
        var payload = JsonSerializer.Serialize(
            new SynchronousOneCommand(
                "synchronousOne",
                requestId,
                new SynchronousOneData(
                    _employeeOptions.EmployeeNumberId,
                    1,
                    1)),
            JsonOptions);

        var message = BuildMessage(topics.OrderTopic, payload);

        try
        {
            var responseMessage =
                await _publisher.PublishAndWaitForResponseAsync(
                    message,
                    topics.InfoTopic,
                    response => IsMatchingStatusResponse(
                        response,
                        requestId,
                        topics.DeviceId),
                    ResponseTimeout,
                    cancellationToken);

            var response =
                JsonSerializer.Deserialize<SynchronousOneResponse>(
                    Encoding.UTF8.GetString(responseMessage.Payload),
                    JsonOptions)
                ?? throw new InvalidOperationException(
                    "The device returned an empty lock status response.");

            if (response.Code == 400)
            {
                return new DeviceEmployeeStatus(
                    requestId,
                    false,
                    false);
            }

            if (response.Code != 200)
            {
                throw new InvalidOperationException(
                    $"The device returned status code {response.Code} while checking the lock status.");
            }

            var employee = response.OneInfo?.FirstOrDefault(
                item => string.Equals(
                    item.EmployeeNumberId,
                    _employeeOptions.EmployeeNumberId,
                    StringComparison.Ordinal));

            return new DeviceEmployeeStatus(
                requestId,
                employee is not null,
                employee?.EmployeeType == _employeeOptions.EmployeeType);
        }
        catch (TimeoutException exception)
        {
            throw new DeviceCommandTimeoutException(
                clientId,
                "lock status",
                exception);
        }
    }

    public async Task<DeviceEmployeeCommandResponse> LockAsync(
        string clientId,
        string employeeImageUrl,
        CancellationToken cancellationToken)
    {
        var employeeStatus = await GetEmployeeStatusAsync(
            clientId,
            cancellationToken);

        if (employeeStatus.IsLocked)
        {
            return new DeviceEmployeeCommandResponse(
                employeeStatus.RequestId,
                true,
                "The device is already locked.");
        }

        var imagePath = Path.GetFullPath(
            Path.Combine(
                _environment.ContentRootPath,
                _employeeOptions.ImagePath));

        if (!File.Exists(imagePath))
        {
            throw new EmployeeImageUnavailableException(
                _employeeOptions.ImagePath);
        }

        if (!Uri.TryCreate(
                employeeImageUrl,
                UriKind.Absolute,
                out var imageUri) ||
            imageUri.Scheme is not ("http" or "https"))
        {
            throw new InvalidOperationException(
                "The employee image URL must be an absolute HTTP or HTTPS URL.");
        }

        if (employeeStatus.Exists)
        {
            var deleteResponse = await SendEmployeeCommandAsync(
                clientId,
                "employee_delete",
                requestId => new EmployeeDeleteCommand(
                    "employee_delete",
                    requestId,
                    0,
                    [
                        new EmployeeDeleteData(
                            _employeeOptions.EmployeeNumberId)
                    ]),
                cancellationToken);

            if (!deleteResponse.Success)
            {
                return deleteResponse;
            }
        }

        return await SendEmployeeCommandAsync(
            clientId,
            "employee_add",
            requestId => new EmployeeAddCommand(
                "employee_add",
                requestId,
                [
                    new EmployeeAddData(
                        _employeeOptions.EmployeeId,
                        _employeeOptions.EmployeeNumberId,
                        _employeeOptions.EmployeeName,
                        _employeeOptions.EmployeeType,
                        _employeeOptions.EmployeePhone,
                        new DevicePassBean(
                            _employeeOptions.DevicePassNumber,
                            _employeeOptions.DevicePassTimeOver),
                        _employeeOptions.FaceType,
                        _employeeOptions.EmployeePhotoWay,
                        employeeImageUrl)
                ]),
            cancellationToken);
    }

    public Task<DeviceEmployeeCommandResponse> UnlockAsync(
        string clientId,
        CancellationToken cancellationToken)
    {
        return SendEmployeeCommandAsync(
            clientId,
            "employee_delete",
            requestId => new EmployeeDeleteCommand(
                "employee_delete",
                requestId,
                0,
                [
                    new EmployeeDeleteData(
                        _employeeOptions.EmployeeNumberId)
                ]),
            cancellationToken);
    }

    private async Task<DeviceEmployeeCommandResponse> SendEmployeeCommandAsync(
        string clientId,
        string commandType,
        Func<string, object> createPayload,
        CancellationToken cancellationToken)
    {
        var topics = await ResolveDeviceTopicsAsync(
            clientId,
            cancellationToken);
        var requestId = NewRequestId();
        var payload = JsonSerializer.Serialize(
            createPayload(requestId),
            JsonOptions);
        var message = BuildMessage(topics.OrderTopic, payload);

        try
        {
            var responseMessage =
                await _publisher.PublishAndWaitForResponseAsync(
                    message,
                    topics.ResultTopic,
                    response => IsMatchingEmployeeAcknowledgement(
                        response,
                        commandType,
                        requestId,
                        topics.DeviceId),
                    ResponseTimeout,
                    cancellationToken);

            var acknowledgement =
                JsonSerializer.Deserialize<EmployeeCommandAcknowledgement>(
                    Encoding.UTF8.GetString(responseMessage.Payload),
                    JsonOptions)
                ?? throw new InvalidOperationException(
                    $"The device returned an empty {commandType} acknowledgement.");

            return new DeviceEmployeeCommandResponse(
                acknowledgement.Log_id,
                acknowledgement.Code == 200,
                acknowledgement.Msg);
        }
        catch (TimeoutException exception)
        {
            throw new DeviceCommandTimeoutException(
                clientId,
                commandType,
                exception);
        }
    }

    private async Task<DeviceTopics> ResolveDeviceTopicsAsync(
        string clientId,
        CancellationToken cancellationToken)
    {
        var client = await _connectionManager.GetConnectedClientAsync(
            clientId,
            cancellationToken);

        if (client is null)
        {
            throw new DeviceNotConnectedException(clientId);
        }

        if (string.IsNullOrWhiteSpace(client.Username))
        {
            throw new InvalidOperationException(
                $"Connected MQTT client '{clientId}' has no username.");
        }

        var user = await _authenticationService.GetUserAsync(client.Username);
        if (user is null)
        {
            throw new InvalidOperationException(
                $"No MQTT user was found for client '{clientId}'.");
        }

        var hierarchyTopic =
            await _topicTemplateResolver.ResolveHierarchyTopicAsync(
                user,
                cancellationToken);

        if (hierarchyTopic is null ||
            !hierarchyTopic.EndsWith("/#", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Could not resolve a valid MQTT topic prefix for client '{clientId}'.");
        }

        var topicPrefix = hierarchyTopic[..^1];
        var deviceId = clientId.StartsWith(
                           _deviceOptions.ClientKey,
                           StringComparison.Ordinal)
            ? clientId[_deviceOptions.ClientKey.Length..]
            : clientId;

        return new DeviceTopics(
            deviceId,
            $"{topicPrefix}order/{_deviceOptions.Token}/{deviceId}",
            $"{topicPrefix}server/result/{_deviceOptions.Token}/{deviceId}",
            $"{topicPrefix}info/{_deviceOptions.Token}/{deviceId}");
    }

    private static MqttApplicationMessage BuildMessage(
        string topic,
        string payload)
    {
        return new MqttApplicationMessageBuilder()
            .WithTopic(topic)
            .WithPayload(payload)
            .WithQualityOfServiceLevel(
                MqttQualityOfServiceLevel.AtLeastOnce)
            .Build();
    }

    private static JsonElement MergeJsonObjects(
        JsonElement currentData,
        JsonElement updateData)
    {
        var current = currentData.ValueKind == JsonValueKind.Object
            ? JsonNode.Parse(currentData.GetRawText()) as JsonObject
            : null;
        current ??= new JsonObject();

        var updates = JsonNode.Parse(updateData.GetRawText()) as JsonObject
            ?? new JsonObject();

        MergeJsonObject(current, updates);

        using var document =
            JsonDocument.Parse(current.ToJsonString());
        return document.RootElement.Clone();
    }

    private static void MergeJsonObject(
        JsonObject current,
        JsonObject updates)
    {
        foreach (var (propertyName, updateNode) in updates)
        {
            if (updateNode is JsonObject updateObject &&
                current[propertyName] is JsonObject currentObject)
            {
                MergeJsonObject(currentObject, updateObject);
            }
            else
            {
                current[propertyName] = updateNode?.DeepClone();
            }
        }
    }

    private static string NewRequestId() =>
        Guid.NewGuid().ToString("N");

    private bool IsMatchingRebootAcknowledgement(
        MqttApplicationMessage message,
        string requestId,
        string deviceId)
    {
        var acknowledgement =
            DeserializeResponse<RebootAcknowledgement>(
                message,
                "reboot");

        return acknowledgement is not null &&
               string.Equals(
                   acknowledgement.Type,
                   "reboot",
                   StringComparison.Ordinal) &&
               MatchesRequest(
                   acknowledgement.Log_id,
                   acknowledgement.DeviceId,
                   requestId,
                   deviceId);
    }

    private bool IsMatchingRecoverAcknowledgement(
        MqttApplicationMessage message,
        string requestId,
        string deviceId)
    {
        var acknowledgement =
            DeserializeResponse<RecoverAcknowledgement>(
                message,
                "recover");

        return acknowledgement is not null &&
               string.Equals(
                   acknowledgement.Type,
                   "recover",
                   StringComparison.Ordinal) &&
               MatchesRequest(
                   acknowledgement.Log_id,
                   acknowledgement.DeviceId,
                   requestId,
                   deviceId);
    }

    private bool IsMatchingLogResponse(
        MqttApplicationMessage message,
        string requestId,
        string deviceId)
    {
        var response =
            DeserializeResponse<LogResponse>(
                message,
                "log");

        return response is not null &&
               string.Equals(
                   response.Type,
                   "log",
                   StringComparison.Ordinal) &&
               MatchesRequest(
                   response.Log_id,
                   response.DeviceId,
                   requestId,
                   deviceId);
    }

    private bool IsMatchingFirmwareAcknowledgement(
        MqttApplicationMessage message,
        string requestId,
        string deviceId)
    {
        var acknowledgement =
            DeserializeResponse<FirmwareAcknowledgement>(
                message,
                "firmware");

        return acknowledgement is not null &&
               string.Equals(
                   acknowledgement.Type,
                   "firmware",
                   StringComparison.Ordinal) &&
               string.Equals(
                   acknowledgement.Log_id,
                   requestId,
                   StringComparison.Ordinal) &&
               string.Equals(
                   acknowledgement.DeviceId,
                   deviceId,
                   StringComparison.Ordinal);
    }

    private bool IsMatchingParameterGetResponse(
        MqttApplicationMessage message,
        string requestId,
        string deviceId)
    {
        var response =
            DeserializeResponse<ParameterGetResponse>(
                message,
                "param_get");

        return response is not null &&
               string.Equals(
                   response.Type,
                   "param_upload",
                   StringComparison.Ordinal) &&
               string.Equals(
                   response.Log_id,
                   requestId,
                   StringComparison.Ordinal) &&
               response.Data.ValueKind == JsonValueKind.Object &&
               response.Data.TryGetProperty("deviceId", out var responseDeviceId) &&
               responseDeviceId.ValueKind == JsonValueKind.String &&
               string.Equals(
                   responseDeviceId.GetString(),
                   deviceId,
                   StringComparison.Ordinal);
    }

    private bool IsMatchingParameterSendAcknowledgement(
        MqttApplicationMessage message,
        string requestId,
        string deviceId)
    {
        var acknowledgement =
            DeserializeResponse<ParameterSendAcknowledgement>(
                message,
                "param_send");

        return acknowledgement is not null &&
               string.Equals(
                   acknowledgement.Type,
                   "param_send",
                   StringComparison.Ordinal) &&
               MatchesRequest(
                   acknowledgement.Log_id,
                   acknowledgement.DeviceId,
                   requestId,
                   deviceId);
    }

    private bool IsMatchingEmployeeAcknowledgement(
        MqttApplicationMessage message,
        string commandType,
        string requestId,
        string deviceId)
    {
        var acknowledgement =
            DeserializeResponse<EmployeeCommandAcknowledgement>(
                message,
                commandType);

        return acknowledgement is not null &&
               string.Equals(
                   acknowledgement.Type,
                   commandType,
                   StringComparison.Ordinal) &&
               MatchesRequest(
                   acknowledgement.Log_id,
                   acknowledgement.DeviceId,
                   requestId,
                   deviceId);
    }

    private bool IsMatchingStatusResponse(
        MqttApplicationMessage message,
        string requestId,
        string deviceId)
    {
        var response =
            DeserializeResponse<SynchronousOneResponse>(
                message,
                "lock status");

        return response is not null &&
               string.Equals(
                   response.Type,
                   "syncPersonOne",
                   StringComparison.Ordinal) &&
               MatchesRequest(
                   response.Log_id,
                   response.DeviceId,
                   requestId,
                   deviceId);
    }

    private T? DeserializeResponse<T>(
        MqttApplicationMessage message,
        string responseType)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(
                Encoding.UTF8.GetString(message.Payload),
                JsonOptions);
        }
        catch (JsonException exception)
        {
            _logger.LogWarning(
                exception,
                "Received an invalid {ResponseType} MQTT response.",
                responseType);
            return default;
        }
    }

    private static bool MatchesRequest(
        string responseRequestId,
        string responseDeviceId,
        string requestId,
        string deviceId)
    {
        return string.Equals(
                   responseRequestId,
                   requestId,
                   StringComparison.Ordinal) &&
               string.Equals(
                   responseDeviceId,
                   deviceId,
                   StringComparison.Ordinal);
    }

    private sealed record DeviceTopics(
        string DeviceId,
        string OrderTopic,
        string ResultTopic,
        string InfoTopic);

    private sealed record DeviceEmployeeStatus(
        string RequestId,
        bool Exists,
        bool IsLocked);

    private sealed record RebootCommand(
        string Type,
        string Log_id,
        JsonElement Data);

    private sealed record RebootAcknowledgement(
        string Type,
        string DeviceId,
        uint Time,
        string Log_id,
        JsonElement Data,
        uint Code,
        string? Msg);

    private sealed record RecoverCommand(
        string Type,
        string Log_id,
        JsonElement Data);

    private sealed record RecoverAcknowledgement(
        string Type,
        string DeviceId,
        string Log_id,
        uint Code,
        JsonElement Data,
        string? Msg,
        uint Time);

    private sealed record LogCommand(
        string Type,
        string Log_id);

    private sealed record LogResponse(
        string Type,
        string DeviceId,
        string Log_id,
        uint Code,
        string? Msg,
        uint Time,
        LogResponseData Data);

    private sealed record LogResponseData(
        string FileType,
        string Url);

    private sealed record FirmwareCommand(
        string Type,
        string Log_id,
        FirmwareCommandData Data);

    private sealed record FirmwareCommandData(
        [property: JsonPropertyName("parameterFirmwareMsg")]
        string ParameterFirmwareMsg,
        [property: JsonPropertyName("parameterFirmwarePath")]
        string ParameterFirmwarePath,
        [property: JsonPropertyName("parameterFirmwareMd5")]
        string ParameterFirmwareMd5);

    private sealed record FirmwareAcknowledgement(
        string Type,
        [property: JsonPropertyName("device_id")]
        string DeviceId,
        string Log_id,
        uint Code,
        JsonElement Data,
        string? Msg,
        uint Time);

    private sealed record ParameterGetCommand(
        string Type,
        string Log_id,
        JsonElement Data);

    private sealed record ParameterGetResponse(
        string Type,
        string Log_id,
        JsonElement Data,
        uint? Code,
        string? Msg);

    private sealed record ParameterSendCommand(
        string Type,
        string Log_id,
        JsonElement Data);

    private sealed record ParameterSendAcknowledgement(
        string Type,
        string DeviceId,
        uint Time,
        string Log_id,
        JsonElement Data,
        uint Code,
        string? Msg);

    private sealed record SynchronousOneCommand(
        string Type,
        string Log_id,
        SynchronousOneData Data);

    private sealed record SynchronousOneData(
        string EmployeeNumberId,
        int Person,
        int AccessRules);

    private sealed record SynchronousOneResponse(
        string Type,
        string DeviceId,
        string Log_id,
        uint Code,
        List<EmployeeInfo>? OneInfo);

    private sealed record EmployeeInfo(
        string EmployeeNumberId,
        int EmployeeType);

    private sealed record EmployeeAddCommand(
        string Type,
        string Log_id,
        EmployeeAddData[] Data);

    private sealed record EmployeeAddData(
        [property: JsonPropertyName("EmployeeId")] string EmployeeId,
        [property: JsonPropertyName("EmployeeNumberId")] string EmployeeNumberId,
        [property: JsonPropertyName("EmployeeName")] string EmployeeName,
        [property: JsonPropertyName("EmployeeType")] int EmployeeType,
        [property: JsonPropertyName("EmployeePhone")] string EmployeePhone,
        [property: JsonPropertyName("DevicePassBean")] DevicePassBean DevicePassBean,
        [property: JsonPropertyName("FaceType")] string FaceType,
        [property: JsonPropertyName("EmployeePhotoWay")] string EmployeePhotoWay,
        [property: JsonPropertyName("EmployeePhoto")] string EmployeePhoto);

    private sealed record DevicePassBean(
        [property: JsonPropertyName("DevicePassNumber")] int DevicePassNumber,
        [property: JsonPropertyName("DevicePassTimeOver")] int DevicePassTimeOver);

    private sealed record EmployeeDeleteCommand(
        string Type,
        string Log_id,
        int Empty,
        EmployeeDeleteData[] Data2);

    private sealed record EmployeeDeleteData(
        string EmployeeNumberId);

    private sealed record EmployeeCommandAcknowledgement(
        string Type,
        string DeviceId,
        string Log_id,
        uint Code,
        string? Msg);
}

public sealed class DeviceNotConnectedException(string clientId)
    : Exception($"Device '{clientId}' is not currently connected.");

public sealed class RebootConfirmationTimeoutException(
    string clientId,
    Exception innerException)
    : TimeoutException(
        $"Device '{clientId}' did not confirm the reboot within 20 seconds.",
        innerException);

public sealed class DeviceCommandTimeoutException(
    string clientId,
    string command,
    Exception innerException)
    : TimeoutException(
        $"Device '{clientId}' did not respond to '{command}' within 20 seconds.",
        innerException);

public sealed class EmployeeImageUnavailableException(string imagePath)
    : Exception(
        $"The configured employee image '{imagePath}' was not found. Add the image to the API assets directory.");
