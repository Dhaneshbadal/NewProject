using System.Text.Json;
using System.Text.Json.Serialization;

namespace FrontendMqttnet.ViewModels
{
    public sealed class DeviceParametersResponse
    {
        public string RequestId { get; set; } = string.Empty;

        public bool Success { get; set; }

        public string? Message { get; set; }

        public JsonElement Data { get; set; }
    }

    public sealed class DeviceParameterCommandResponse
    {
        public string RequestId { get; set; } = string.Empty;

        public bool Success { get; set; }

        public string? Message { get; set; }
    }

    public sealed class DeviceRecoverResponse
    {
        public string RequestId { get; set; } = string.Empty;

        public bool Success { get; set; }

        public string? Message { get; set; }
    }

    public sealed class DeviceLogResponse
    {
        public string RequestId { get; set; } = string.Empty;

        public bool Success { get; set; }

        public string? Message { get; set; }

        public string? FileType { get; set; }

        public string? Url { get; set; }
    }

    public sealed record DeviceLogPageViewModel(
        string DeviceId,
        string FileType,
        string DownloadUrl);

    public sealed record DeviceFirmwareUpdateRequest(
        [property: JsonPropertyName("parameterFirmwareMsg")]
        string ParameterFirmwareMsg,
        [property: JsonPropertyName("parameterFirmwarePath")]
        string ParameterFirmwarePath,
        [property: JsonPropertyName("parameterFirmwareMd5")]
        string ParameterFirmwareMd5);

    public sealed class DeviceFirmwareResponse
    {
        public string RequestId { get; set; } = string.Empty;

        public bool Success { get; set; }

        public string? Message { get; set; }
    }
}
