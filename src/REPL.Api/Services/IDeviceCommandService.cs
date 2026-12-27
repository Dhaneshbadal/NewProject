using System.Text.Json.Serialization;

namespace REPL.Api.Services;

public interface IDeviceCommandService
{
    Task<RebootDeviceResponse> RebootAsync(
        string clientId,
        CancellationToken cancellationToken);

    Task<DeviceRecoverResponse> RecoverAsync(
        string clientId,
        CancellationToken cancellationToken);

    Task<DeviceLogResponse> GetLogAsync(
        string clientId,
        CancellationToken cancellationToken);

    Task<DeviceFirmwareResponse> UpdateFirmwareAsync(
        string clientId,
        DeviceFirmwareUpdateRequest request,
        CancellationToken cancellationToken);

    Task<DeviceParametersResponse> GetParametersAsync(
        string clientId,
        CancellationToken cancellationToken);

    Task<DeviceParameterCommandResponse> SendParametersAsync(
        string clientId,
        System.Text.Json.JsonElement data,
        CancellationToken cancellationToken);

    Task<DeviceLockStatusResponse> GetLockStatusAsync(
        string clientId,
        CancellationToken cancellationToken);

    Task<DeviceEmployeeCommandResponse> LockAsync(
        string clientId,
        string employeeImageUrl,
        CancellationToken cancellationToken);

    Task<DeviceEmployeeCommandResponse> UnlockAsync(
        string clientId,
        CancellationToken cancellationToken);
}

public sealed record RebootDeviceResponse(
    string RequestId,
    bool Success,
    string? Message);

public sealed record DeviceRecoverResponse(
    string RequestId,
    bool Success,
    string? Message);

public sealed record DeviceLogResponse(
    string RequestId,
    bool Success,
    string? Message,
    string? FileType,
    string? Url);

public sealed record DeviceFirmwareUpdateRequest(
    [property: JsonPropertyName("parameterFirmwareMsg")]
    string ParameterFirmwareMsg,
    [property: JsonPropertyName("parameterFirmwarePath")]
    string ParameterFirmwarePath,
    [property: JsonPropertyName("parameterFirmwareMd5")]
    string ParameterFirmwareMd5);

public sealed record DeviceFirmwareResponse(
    string RequestId,
    bool Success,
    string? Message);

public sealed record DeviceLockStatusResponse(
    string EmployeeNumberId,
    bool IsLocked);

public sealed record DeviceParametersResponse(
    string RequestId,
    bool Success,
    string? Message,
    System.Text.Json.JsonElement Data);

public sealed record DeviceParameterCommandResponse(
    string RequestId,
    bool Success,
    string? Message);

public sealed record DeviceEmployeeCommandResponse(
    string RequestId,
    bool Success,
    string? Message);
