using FrontendMqttnet.Services;
using FrontendMqttnet.ViewModels;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Text.Json;
namespace FrontendMqttnet.Controllers
{
    public class ClientController : Controller
    {
        private readonly ClientService _clientService;
        public ClientController(ClientService clientService)
        { _clientService = clientService; }
        [HttpGet]
        public async Task<IActionResult> ConnectedClientList()
        {
            var token = HttpContext.Session.GetString("AccessToken");
            if (string.IsNullOrEmpty(token))
            {
                return RedirectToAction("Login", "Login");
            }
            var clients = await _clientService.GetConnectedClientsAsync(token);
            return View(clients);
        }
        [HttpGet]
        public async Task<IActionResult> ClientDetails(
            string id,
            CancellationToken cancellationToken)
        {
            var token = HttpContext.Session.GetString("AccessToken");

            if (string.IsNullOrEmpty(token))
            {
                return RedirectToAction("Login", "Login");
            }

            var client =
                await _clientService.GetConnectedClientAsync(
                    id,
                    token);

            var clientIsConnected = client is not null;

            if (client is null &&
                TempData["ClientDetailsSnapshot"] is string snapshot)
            {
                client = JsonSerializer.Deserialize<ClientDetailsResponse>(
                    snapshot);
            }

            if (client == null)
            {
                return Content("Clientss API returned no data for: " + id);
            }

            ViewData["IsClientConnected"] = clientIsConnected;

            if (clientIsConnected)
            {
                try
                {
                    var lockStatus =
                        await _clientService.GetDeviceLockStatusAsync(
                            id,
                            token,
                            cancellationToken);

                    ViewData["IsDeviceLocked"] = lockStatus.IsLocked;
                    ViewData["IsDeviceLockStatusAvailable"] = true;
                }
                catch (HttpRequestException exception)
                {
                    ViewData["DeviceLockStatusError"] = exception.Message;
                }

                try
                {
                    var parameters =
                        await _clientService.GetDeviceParametersAsync(
                            id,
                            token,
                            cancellationToken);

                    if (parameters.Success)
                    {
                        ViewData["DeviceParameters"] =
                            parameters.Data.ValueKind == JsonValueKind.Object
                                ? JsonSerializer.Serialize(
                                    parameters.Data,
                                    new JsonSerializerOptions
                                    {
                                        WriteIndented = true
                                    })
                                : "{}";
                        ViewData["DeviceParametersAvailable"] = true;
                    }
                    else
                    {
                        ViewData["DeviceParametersError"] =
                            parameters.Message ??
                            "The device did not return its parameters.";
                    }
                }
                catch (HttpRequestException exception)
                {
                    ViewData["DeviceParametersError"] = exception.Message;
                }
            }

            return View(client);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendParameters(
            string id,
            string parametersJson,
            CancellationToken cancellationToken)
        {
            var token = HttpContext.Session.GetString("AccessToken");
            if (string.IsNullOrEmpty(token))
            {
                return RedirectToAction("Login", "Login");
            }

            JsonElement data;
            try
            {
                using var document = JsonDocument.Parse(parametersJson);
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                {
                    throw new JsonException("Parameter settings must be a JSON object.");
                }

                data = document.RootElement.Clone();
            }
            catch (JsonException exception)
            {
                TempData["ErrorMessage"] = exception.Message;
                return RedirectToAction(nameof(ClientDetails), new { id });
            }

            var clientDetails =
                await _clientService.GetConnectedClientAsync(id, token);
            if (clientDetails is not null)
            {
                TempData["ClientDetailsSnapshot"] =
                    JsonSerializer.Serialize(clientDetails);
            }

            try
            {
                var response =
                    await _clientService.SendDeviceParametersAsync(
                        id,
                        token,
                        data,
                        cancellationToken);

                TempData[response.Success ? "SuccessMessage" : "ErrorMessage"] =
                    response.Message ??
                    (response.Success
                        ? $"Device '{id}' parameters were updated."
                        : $"Device '{id}' rejected the parameter update.");
            }
            catch (HttpRequestException exception)
            {
                TempData["ErrorMessage"] = exception.Message;
            }
            catch (InvalidOperationException exception)
            {
                TempData["ErrorMessage"] = exception.Message;
            }

            if (clientDetails is null)
            {
                return RedirectToAction(nameof(ConnectedClientList));
            }

            return RedirectToAction(nameof(ClientDetails), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RebootDevice(
            string id,
            CancellationToken cancellationToken)
        {
            var token = HttpContext.Session.GetString("AccessToken");
            if (string.IsNullOrEmpty(token))
            {
                return RedirectToAction("Login", "Login");
            }

            var clientDetails =
                await _clientService.GetConnectedClientAsync(id, token);

            if (clientDetails is not null)
            {
                TempData["ClientDetailsSnapshot"] =
                    JsonSerializer.Serialize(clientDetails);
            }

            try
            {
                var response = await _clientService.RebootDeviceAsync(
                    id,
                    token,
                    cancellationToken);

                if (response.Success)
                {
                    TempData["SuccessMessage"] =
                        response.Message ?? $"Device '{id}' confirmed the reboot.";
                }
                else
                {
                    TempData["ErrorMessage"] =
                        response.Message ?? $"Device '{id}' reported that reboot failed.";
                }
            }
            catch (HttpRequestException exception)
            {
                TempData["ErrorMessage"] = exception.Message;
            }

            if (clientDetails is null)
            {
                return RedirectToAction(nameof(ConnectedClientList));
            }

            return RedirectToAction(
                nameof(ClientDetails),
                new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecoverDevice(
            string id,
            CancellationToken cancellationToken)
        {
            var token = HttpContext.Session.GetString("AccessToken");
            if (string.IsNullOrEmpty(token))
            {
                return RedirectToAction("Login", "Login");
            }

            var clientDetails =
                await _clientService.GetConnectedClientAsync(id, token);

            if (clientDetails is not null)
            {
                TempData["ClientDetailsSnapshot"] =
                    JsonSerializer.Serialize(clientDetails);
            }

            try
            {
                var response = await _clientService.RecoverDeviceAsync(
                    id,
                    token,
                    cancellationToken);

                TempData[response.Success ? "SuccessMessage" : "ErrorMessage"] =
                    response.Message ??
                    (response.Success
                        ? $"Device '{id}' was restored to factory settings."
                        : $"Device '{id}' rejected the factory reset.");
            }
            catch (HttpRequestException exception)
            {
                TempData["ErrorMessage"] = exception.Message;
            }

            if (clientDetails is null)
            {
                return RedirectToAction(nameof(ConnectedClientList));
            }

            return RedirectToAction(
                nameof(ClientDetails),
                new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GetDeviceLog(
            string id,
            CancellationToken cancellationToken)
        {
            var token = HttpContext.Session.GetString("AccessToken");
            if (string.IsNullOrEmpty(token))
            {
                return RedirectToAction("Login", "Login");
            }

            try
            {
                var response = await _clientService.GetDeviceLogAsync(
                    id,
                    token,
                    cancellationToken);

                if (!response.Success)
                {
                    TempData["ErrorMessage"] =
                        response.Message ??
                        $"Device '{id}' could not provide its log.";
                    return RedirectToAction(nameof(ClientDetails), new { id });
                }

                if (TryDecodeLogPayload(
                        response.Url,
                        response.FileType,
                        out var logBytes,
                        out var contentType,
                        out var fileName))
                {
                    return File(logBytes, contentType, fileName);
                }

                if (response.FileType is { } fileType &&
                    string.Equals(
                        fileType,
                        "oss",
                        StringComparison.OrdinalIgnoreCase) &&
                    Uri.TryCreate(
                        response.Url,
                        UriKind.Absolute,
                        out var logUri) &&
                    logUri.Scheme is "http" or "https")
                {
                    return View(
                        "DeviceLog",
                        new DeviceLogPageViewModel(
                            id,
                            fileType,
                            logUri.AbsoluteUri));
                }

                TempData["ErrorMessage"] =
                    "The device returned an unsupported or invalid log format or URL.";
            }
            catch (HttpRequestException exception)
            {
                TempData["ErrorMessage"] = exception.Message;
            }

            return RedirectToAction(nameof(ClientDetails), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateDeviceFirmware(
            string id,
            string firmwareMessage,
            string firmwarePath,
            string firmwareMd5,
            CancellationToken cancellationToken)
        {
            var token = HttpContext.Session.GetString("AccessToken");
            if (string.IsNullOrEmpty(token))
            {
                return RedirectToAction("Login", "Login");
            }

            if (string.IsNullOrWhiteSpace(firmwareMessage) ||
                string.IsNullOrWhiteSpace(firmwarePath) ||
                string.IsNullOrWhiteSpace(firmwareMd5))
            {
                TempData["ErrorMessage"] =
                    "Firmware version, URL, and MD5 are all required.";
                return RedirectToAction(nameof(ClientDetails), new { id });
            }

            var clientDetails =
                await _clientService.GetConnectedClientAsync(id, token);

            if (clientDetails is not null)
            {
                TempData["ClientDetailsSnapshot"] =
                    JsonSerializer.Serialize(clientDetails);
            }

            try
            {
                var response =
                    await _clientService.UpdateDeviceFirmwareAsync(
                        id,
                        token,
                        new DeviceFirmwareUpdateRequest(
                            firmwareMessage,
                            firmwarePath,
                            firmwareMd5),
                        cancellationToken);

                TempData[response.Success ? "SuccessMessage" : "ErrorMessage"] =
                    response.Message ??
                    (response.Success
                        ? $"Firmware update '{firmwareMessage}' was accepted by device '{id}'."
                        : $"Device '{id}' rejected the firmware update.");
            }
            catch (HttpRequestException exception)
            {
                TempData["ErrorMessage"] = exception.Message;
            }
            catch (InvalidOperationException exception)
            {
                TempData["ErrorMessage"] = exception.Message;
            }

            if (clientDetails is null)
            {
                return RedirectToAction(nameof(ConnectedClientList));
            }

            return RedirectToAction(
                nameof(ClientDetails),
                new { id });
        }

        private static bool TryDecodeLogPayload(
            string? payload,
            string? fileType,
            out byte[] bytes,
            out string contentType,
            out string fileName)
        {
            bytes = [];
            contentType = "application/octet-stream";
            fileName = "device-log.bin";

            if (string.IsNullOrWhiteSpace(payload))
            {
                return false;
            }

            var base64Payload = payload;
            if (string.Equals(
                    fileType,
                    "base",
                    StringComparison.OrdinalIgnoreCase) &&
                payload.StartsWith(
                    "base64:",
                    StringComparison.OrdinalIgnoreCase))
            {
                base64Payload = payload["base64:".Length..];
            }
            else if (payload.StartsWith(
                         "data:",
                         StringComparison.OrdinalIgnoreCase))
            {
                var separator = payload.IndexOf(',');
                if (separator < 0)
                {
                    return false;
                }

                var metadata = payload[5..separator].Split(';');
                if (metadata.Length < 2 ||
                    !string.Equals(
                        metadata[^1],
                        "base64",
                        StringComparison.OrdinalIgnoreCase) ||
                    !MediaTypeHeaderValue.TryParse(
                        metadata[0],
                        out var parsedMediaType))
                {
                    return false;
                }

                var mediaType = parsedMediaType.MediaType;
                if (string.IsNullOrWhiteSpace(mediaType))
                {
                    return false;
                }

                contentType = mediaType;
                fileName = string.Equals(
                    mediaType,
                    "text/plog",
                    StringComparison.OrdinalIgnoreCase)
                    ? "device-log.plog"
                    : "device-log.bin";
                base64Payload = payload[(separator + 1)..];
            }
            else
            {
                return false;
            }

            try
            {
                bytes = Convert.FromBase64String(base64Payload);
                return true;
            }
            catch (FormatException)
            {
                bytes = [];
                return false;
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> LockDevice(
            string id,
            CancellationToken cancellationToken)
        {
            return SendDeviceLockCommandAsync(
                id,
                locked: true,
                cancellationToken);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> UnlockDevice(
            string id,
            CancellationToken cancellationToken)
        {
            return SendDeviceLockCommandAsync(
                id,
                locked: false,
                cancellationToken);
        }

        private async Task<IActionResult> SendDeviceLockCommandAsync(
            string id,
            bool locked,
            CancellationToken cancellationToken)
        {
            var token = HttpContext.Session.GetString("AccessToken");
            if (string.IsNullOrEmpty(token))
            {
                return RedirectToAction("Login", "Login");
            }

            var clientDetails =
                await _clientService.GetConnectedClientAsync(id, token);

            if (clientDetails is not null)
            {
                TempData["ClientDetailsSnapshot"] =
                    JsonSerializer.Serialize(clientDetails);
            }

            try
            {
                var response = locked
                    ? await _clientService.LockDeviceAsync(
                        id,
                        token,
                        cancellationToken)
                    : await _clientService.UnlockDeviceAsync(
                        id,
                        token,
                        cancellationToken);

                if (response.Success)
                {
                    TempData["SuccessMessage"] =
                        response.Message ??
                        $"Device '{id}' was {(locked ? "locked" : "unlocked")}.";
                }
                else
                {
                    TempData["ErrorMessage"] =
                        response.Message ??
                        $"Device '{id}' could not be {(locked ? "locked" : "unlocked")}.";
                }
            }
            catch (HttpRequestException exception)
            {
                TempData["ErrorMessage"] = exception.Message;
            }

            if (clientDetails is null)
            {
                return RedirectToAction(nameof(ConnectedClientList));
            }

            return RedirectToAction(
                nameof(ClientDetails),
                new { id });
        }
    }
    }