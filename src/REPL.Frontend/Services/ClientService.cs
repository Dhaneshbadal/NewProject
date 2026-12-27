using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FrontendMqttnet.ViewModels;

namespace FrontendMqttnet.Services
{
    public class ClientService
    {
        private readonly HttpClient _httpClient;

        public ClientService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        // Get All Connected Clients
        public async Task<List<ClientResponse>> GetConnectedClientsAsync(
            string token)
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    token);

            var response = await _httpClient.GetAsync(
                "api/clients");

            var responseBody =
                await response.Content.ReadAsStringAsync();


            if (!response.IsSuccessStatusCode)
            {
                return new List<ClientResponse>();
            }

            var clients =
                await response.Content
                    .ReadFromJsonAsync<List<ClientResponse>>();

            return clients ?? new List<ClientResponse>();
        }
        public async Task<ClientDetailsResponse?> GetConnectedClientAsync(
    string clientId,
    string token)
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.GetAsync(
                $"api/clients/{Uri.EscapeDataString(clientId)}");

            var responseBody =
                await response.Content.ReadAsStringAsync();


            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            return await response.Content
                .ReadFromJsonAsync<ClientDetailsResponse>();
        }

        public async Task<RebootDeviceResponse> RebootDeviceAsync(
            string clientId,
            string token,
            CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"api/clients/{Uri.EscapeDataString(clientId)}/reboot");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            using var response = await _httpClient.SendAsync(
                request,
                cancellationToken);

            var result = await response.Content
                .ReadFromJsonAsync<RebootDeviceResponse>(
                    cancellationToken: cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    result?.Message ??
                    "The reboot request could not be completed.",
                    null,
                    response.StatusCode);
            }

            return result
                ?? throw new InvalidOperationException(
                    "The API returned an empty reboot response.");
        }

        public async Task<DeviceRecoverResponse> RecoverDeviceAsync(
            string clientId,
            string token,
            CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"api/clients/{Uri.EscapeDataString(clientId)}/recover");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            using var response = await _httpClient.SendAsync(
                request,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw await CreateApiExceptionAsync(
                    response,
                    "The factory reset request could not be completed.",
                    cancellationToken);
            }

            return await response.Content
                .ReadFromJsonAsync<DeviceRecoverResponse>(
                    cancellationToken: cancellationToken)
                ?? throw new InvalidOperationException(
                    "The API returned an empty factory reset response.");
        }

        public async Task<DeviceLogResponse> GetDeviceLogAsync(
            string clientId,
            string token,
            CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"api/clients/{Uri.EscapeDataString(clientId)}/log");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            using var response = await _httpClient.SendAsync(
                request,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw await CreateApiExceptionAsync(
                    response,
                    "The device log could not be retrieved.",
                    cancellationToken);
            }

            return await response.Content
                .ReadFromJsonAsync<DeviceLogResponse>(
                    cancellationToken: cancellationToken)
                ?? throw new InvalidOperationException(
                    "The API returned an empty device log response.");
        }

        public async Task<DeviceFirmwareResponse> UpdateDeviceFirmwareAsync(
            string clientId,
            string token,
            DeviceFirmwareUpdateRequest firmware,
            CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"api/clients/{Uri.EscapeDataString(clientId)}/firmware");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
            request.Content = JsonContent.Create(firmware);

            using var response = await _httpClient.SendAsync(
                request,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw await CreateApiExceptionAsync(
                    response,
                    "The firmware update request could not be completed.",
                    cancellationToken);
            }

            return await response.Content
                .ReadFromJsonAsync<DeviceFirmwareResponse>(
                    cancellationToken: cancellationToken)
                ?? throw new InvalidOperationException(
                    "The API returned an empty firmware update response.");
        }

        public async Task<DeviceParametersResponse> GetDeviceParametersAsync(
            string clientId,
            string token,
            CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"api/clients/{Uri.EscapeDataString(clientId)}/parameters");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            using var response = await _httpClient.SendAsync(
                request,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw await CreateApiExceptionAsync(
                    response,
                    "The device parameters could not be retrieved.",
                    cancellationToken);
            }

            return await response.Content
                .ReadFromJsonAsync<DeviceParametersResponse>(
                    cancellationToken: cancellationToken)
                ?? throw new InvalidOperationException(
                    "The API returned an empty device parameters response.");
        }

        public async Task<DeviceParameterCommandResponse> SendDeviceParametersAsync(
            string clientId,
            string token,
            JsonElement data,
            CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"api/clients/{Uri.EscapeDataString(clientId)}/parameters");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
            request.Content = JsonContent.Create(
                data,
                options: new JsonSerializerOptions(JsonSerializerDefaults.Web));

            using var response = await _httpClient.SendAsync(
                request,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw await CreateApiExceptionAsync(
                    response,
                    "The device parameters could not be updated.",
                    cancellationToken);
            }

            return await response.Content
                .ReadFromJsonAsync<DeviceParameterCommandResponse>(
                    cancellationToken: cancellationToken)
                ?? throw new InvalidOperationException(
                    "The API returned an empty parameter update response.");
        }

        public async Task<DeviceLockStatusResponse> GetDeviceLockStatusAsync(
            string clientId,
            string token,
            CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"api/clients/{Uri.EscapeDataString(clientId)}/lock-status");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            using var response = await _httpClient.SendAsync(
                request,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw await CreateApiExceptionAsync(
                    response,
                    "The device lock status could not be retrieved.",
                    cancellationToken);
            }

            return await response.Content
                .ReadFromJsonAsync<DeviceLockStatusResponse>(
                    cancellationToken: cancellationToken)
                ?? throw new InvalidOperationException(
                    "The API returned an empty device lock status.");
        }

        public Task<DeviceEmployeeCommandResponse> LockDeviceAsync(
            string clientId,
            string token,
            CancellationToken cancellationToken)
        {
            return SendEmployeeCommandAsync(
                clientId,
                "lock",
                token,
                cancellationToken);
        }

        public Task<DeviceEmployeeCommandResponse> UnlockDeviceAsync(
            string clientId,
            string token,
            CancellationToken cancellationToken)
        {
            return SendEmployeeCommandAsync(
                clientId,
                "unlock",
                token,
                cancellationToken);
        }

        private async Task<DeviceEmployeeCommandResponse>
            SendEmployeeCommandAsync(
                string clientId,
                string command,
                string token,
                CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"api/clients/{Uri.EscapeDataString(clientId)}/{command}");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            using var response = await _httpClient.SendAsync(
                request,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw await CreateApiExceptionAsync(
                    response,
                    $"The device {command} request could not be completed.",
                    cancellationToken);
            }

            return await response.Content
                .ReadFromJsonAsync<DeviceEmployeeCommandResponse>(
                    cancellationToken: cancellationToken)
                ?? throw new InvalidOperationException(
                    "The API returned an empty device command response.");
        }

        private static async Task<HttpRequestException> CreateApiExceptionAsync(
            HttpResponseMessage response,
            string fallbackMessage,
            CancellationToken cancellationToken)
        {
            var responseBody = await response.Content.ReadAsStringAsync(
                cancellationToken);

            string? message = null;
            if (!string.IsNullOrWhiteSpace(responseBody))
            {
                try
                {
                    using var document = System.Text.Json.JsonDocument.Parse(
                        responseBody);
                    if (document.RootElement.TryGetProperty(
                            "message",
                            out var messageElement))
                    {
                        message = messageElement.GetString();
                    }
                }
                catch (System.Text.Json.JsonException)
                {
                    message = responseBody;
                }
            }

            return new HttpRequestException(
                message ?? fallbackMessage,
                null,
                response.StatusCode);
        }
    }
}
