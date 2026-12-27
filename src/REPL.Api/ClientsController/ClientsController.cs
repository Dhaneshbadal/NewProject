using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using REPL.Application.Common.Messaging;
using REPL.Api.Services;
using Microsoft.Extensions.Options;

namespace REPL.Api.Controllers;

[ApiController]
[Route("api/clients")]
[Authorize(Roles = "Admin")]
public sealed class ClientsController : ControllerBase
{
    private readonly IClientConnectionManager _connectionManager;
    private readonly IDeviceCommandService _deviceCommandService;
    private readonly DeviceEmployeeOptions _employeeOptions;

    public ClientsController(
        IClientConnectionManager connectionManager,
        IDeviceCommandService deviceCommandService,
        IOptions<DeviceEmployeeOptions> employeeOptions)
    {
        _connectionManager = connectionManager;
        _deviceCommandService = deviceCommandService;
        _employeeOptions = employeeOptions.Value;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var clients =
            await _connectionManager
                .GetConnectedClientsAsync();

        return Ok(clients);
    }

    [HttpGet("{clientId}")]
    public async Task<IActionResult> GetById(
        string clientId)
    {
        var client =
            await _connectionManager
                .GetConnectedClientAsync(clientId);

        if (client is null)
        {
            return NotFound(
                new
                {
                    message = "Client not found."
                });
        }

        return Ok(client);
    }

    [HttpPost("{clientId}/reboot")]
    public async Task<ActionResult<RebootDeviceResponse>> Reboot(
        string clientId,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await _deviceCommandService.RebootAsync(
                clientId,
                cancellationToken);

            return Ok(response);
        }
        catch (DeviceNotConnectedException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (RebootConfirmationTimeoutException exception)
        {
            return StatusCode(
                StatusCodes.Status504GatewayTimeout,
                new { message = exception.Message });
        }
    }

    [HttpPost("{clientId}/recover")]
    public async Task<ActionResult<DeviceRecoverResponse>> Recover(
        string clientId,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _deviceCommandService.RecoverAsync(
                clientId,
                cancellationToken));
        }
        catch (DeviceNotConnectedException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (TimeoutException exception)
        {
            return StatusCode(
                StatusCodes.Status504GatewayTimeout,
                new { message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return StatusCode(
                StatusCodes.Status502BadGateway,
                new { message = exception.Message });
        }
    }

    [HttpGet("{clientId}/log")]
    public async Task<ActionResult<DeviceLogResponse>> GetLog(
        string clientId,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _deviceCommandService.GetLogAsync(
                clientId,
                cancellationToken));
        }
        catch (DeviceNotConnectedException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (TimeoutException exception)
        {
            return StatusCode(
                StatusCodes.Status504GatewayTimeout,
                new { message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return StatusCode(
                StatusCodes.Status502BadGateway,
                new { message = exception.Message });
        }
    }

    [HttpPost("{clientId}/firmware")]
    public async Task<ActionResult<DeviceFirmwareResponse>> UpdateFirmware(
        string clientId,
        [FromBody] DeviceFirmwareUpdateRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _deviceCommandService.UpdateFirmwareAsync(
                clientId,
                request,
                cancellationToken));
        }
        catch (DeviceNotConnectedException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (TimeoutException exception)
        {
            return StatusCode(
                StatusCodes.Status504GatewayTimeout,
                new { message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return StatusCode(
                StatusCodes.Status502BadGateway,
                new { message = exception.Message });
        }
    }

    [HttpGet("{clientId}/parameters")]
    public async Task<ActionResult<DeviceParametersResponse>> GetParameters(
        string clientId,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _deviceCommandService.GetParametersAsync(
                clientId,
                cancellationToken));
        }
        catch (DeviceNotConnectedException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (TimeoutException exception)
        {
            return StatusCode(
                StatusCodes.Status504GatewayTimeout,
                new { message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return StatusCode(
                StatusCodes.Status502BadGateway,
                new { message = exception.Message });
        }
    }

    [HttpPost("{clientId}/parameters")]
    public async Task<ActionResult<DeviceParameterCommandResponse>> SendParameters(
        string clientId,
        [FromBody] System.Text.Json.JsonElement data,
        CancellationToken cancellationToken)
    {
        try
        {
            if (data.ValueKind == System.Text.Json.JsonValueKind.Object &&
                data.TryGetProperty("data", out var nestedData))
            {
                data = nestedData;
            }

            return Ok(await _deviceCommandService.SendParametersAsync(
                clientId,
                data,
                cancellationToken));
        }
        catch (DeviceNotConnectedException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (TimeoutException exception)
        {
            return StatusCode(
                StatusCodes.Status504GatewayTimeout,
                new { message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return StatusCode(
                StatusCodes.Status502BadGateway,
                new { message = exception.Message });
        }
    }

    [HttpGet("{clientId}/lock-status")]
    public async Task<ActionResult<DeviceLockStatusResponse>> GetLockStatus(
        string clientId,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _deviceCommandService.GetLockStatusAsync(
                clientId,
                cancellationToken));
        }
        catch (DeviceNotConnectedException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (TimeoutException exception)
        {
            return StatusCode(
                StatusCodes.Status504GatewayTimeout,
                new { message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return StatusCode(
                StatusCodes.Status502BadGateway,
                new { message = exception.Message });
        }
    }

    [HttpPost("{clientId}/lock")]
    public async Task<ActionResult<DeviceEmployeeCommandResponse>> Lock(
        string clientId,
        CancellationToken cancellationToken)
    {
        try
        {
            var imageUrl = $"{GetPublicBaseUrl()}/assets/image.jpeg";
            return Ok(await _deviceCommandService.LockAsync(
                clientId,
                imageUrl,
                cancellationToken));
        }
        catch (DeviceNotConnectedException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (EmployeeImageUnavailableException exception)
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { message = exception.Message });
        }
        catch (TimeoutException exception)
        {
            return StatusCode(
                StatusCodes.Status504GatewayTimeout,
                new { message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return StatusCode(
                StatusCodes.Status502BadGateway,
                new { message = exception.Message });
        }
    }

    [HttpPost("{clientId}/unlock")]
    public async Task<ActionResult<DeviceEmployeeCommandResponse>> Unlock(
        string clientId,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _deviceCommandService.UnlockAsync(
                clientId,
                cancellationToken));
        }
        catch (DeviceNotConnectedException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (TimeoutException exception)
        {
            return StatusCode(
                StatusCodes.Status504GatewayTimeout,
                new { message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return StatusCode(
                StatusCodes.Status502BadGateway,
                new { message = exception.Message });
        }
    }

    private string GetPublicBaseUrl()
    {
        if (!string.IsNullOrWhiteSpace(_employeeOptions.PublicBaseUrl))
        {
            return _employeeOptions.PublicBaseUrl.TrimEnd('/');
        }

        return $"{Request.Scheme}://{Request.Host}{Request.PathBase}"
            .TrimEnd('/');
    }
}