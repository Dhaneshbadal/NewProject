using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using REPL.Application.Auth.Login;
using REPL.Application.Users;
using REPL.Api.Services;
using MqttBroker.Options;
using MqttBroker.Services;
using REPL.Domain.Entities;

namespace REPL.Api.Auth;

public sealed record LoginResponse(
    string AccessToken,
    Guid UserId,
    string Username,
    string Role
);

public sealed record LoginRequest(
    string Username,
    string Password
);

public class DeviceDataRequest
{
    public string deviceId { get; set; } = string.Empty;

    public long time { get; set; }

    public string product_key { get; set; } = string.Empty;
}

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly LoginHandler _loginHandler;
    private readonly DeviceSignatureService _signatureService;
    private readonly IUserService _userService;
    private readonly ITopicTemplateResolver _topicTemplateResolver;
    private readonly DeviceAuthenticationOptions _deviceOptions;
    private readonly MqttBrokerOptions _mqttOptions;
    private readonly IConfiguration _configuration;

    public AuthController(
        LoginHandler loginHandler,
        DeviceSignatureService signatureService,
        IUserService userService,
        ITopicTemplateResolver topicTemplateResolver,
        IOptions<DeviceAuthenticationOptions> deviceOptions,
        IOptions<MqttBrokerOptions> mqttOptions,
        IConfiguration configuration)
    {
        _loginHandler = loginHandler;
        _signatureService = signatureService;
        _userService = userService;
        _topicTemplateResolver = topicTemplateResolver;
        _deviceOptions = deviceOptions.Value;
        _mqttOptions = mqttOptions.Value;
        _configuration = configuration;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var command = new LoginCommand(
                request.Username,
                request.Password);

            var result =
                await _loginHandler.HandleAsync(
                    command,
                    cancellationToken);

            var response = new LoginResponse(
                result.AccessToken,
                result.UserId,
                result.Username,
                result.Role);

            return Ok(response);
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized(new
            {
                message = "Invalid username or password."
            });
        }
    }

    [HttpPost("validate")]
    public async Task<IActionResult> ReceiveData(
        [FromBody] DeviceDataRequest request,
        CancellationToken cancellationToken)
    {
        string? sign = Request.Headers["sign"].FirstOrDefault();
        Console.WriteLine($"Received sign: {sign}");
        Console.WriteLine($"Received deviceId: {request.deviceId}");
        Console.WriteLine($"Received time: {request.time}");
        Console.WriteLine($"Received product_key: {request.product_key}");

        if (string.IsNullOrWhiteSpace(sign))
        {
            return Unauthorized(new
            {
                success = false,
                message = "Missing signature header."
            });
        }

        string deviceId = request.deviceId;
        long timestamp = request.time;
        long currentTimestamp =
            DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        if (Math.Abs((decimal)currentTimestamp - timestamp) > 300)
        {
            return Unauthorized(new
            {
                success = false,
                message = "Timestamp expired."
            });
        }

        bool valid = _signatureService.ValidateSignature(
            deviceId,
            request.product_key,
            timestamp,
            sign
        );

        if (!valid)
        {
            return Unauthorized(new
            {
                success = false,
                message = "Invalid signature."
            });
        }

        if (!IsValidTopicLevel(_deviceOptions.ClientKey) ||
            !IsValidTopicLevel(deviceId))
        {
            return BadRequest(new
            {
                success = false,
                message = "Client key and device ID must be valid MQTT topic levels."
            });
        }

        var username = $"{_deviceOptions.ClientKey}{deviceId}";

        if (username.Length > 100)
        {
            return BadRequest(new
            {
                success = false,
                message = "The generated MQTT username exceeds 100 characters."
            });
        }

        var adminUsername =
            _configuration["BootstrapAdmin:Username"]
            ?? throw new InvalidOperationException(
                "Bootstrap admin username is not configured.");

        var admin =
            await _userService.GetByUsernameAsync(
                adminUsername,
                cancellationToken)
            ?? throw new InvalidOperationException(
                "Bootstrap admin user has not been initialized.");

        User user;

        try
        {
            user = await _userService.CreateAsync(
                admin.Id,
                username,
                _deviceOptions.MqttPassword,
                _deviceOptions.DeviceRoleName,
                admin.Username,
                cancellationToken);
        }
        catch (InvalidOperationException exception)
            when (exception.Message == "Username already exists.")
        {
            var existingUser =
                await _userService.GetByUsernameAsync(
                    username,
                    cancellationToken);

            if (existingUser is null)
            {
                throw;
            }

            user = existingUser;
        }
        catch (DbUpdateException)
        {
            var existingUser =
                await _userService.GetByUsernameAsync(
                    username,
                    cancellationToken);

            if (existingUser is null)
            {
                throw;
            }

            user = existingUser;
        }

        var hierarchyTopic =
            await _topicTemplateResolver.ResolveHierarchyTopicAsync(
                user,
                cancellationToken);

        if (hierarchyTopic is null ||
            !hierarchyTopic.EndsWith("/#", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Could not resolve a valid MQTT topic prefix for user '{username}'.");
        }

        var topicPrefix =
            hierarchyTopic[..^1];

        return Ok(new
        {
            code = 200,
            msg = "success",
            data = new
            {
                client_key = _deviceOptions.ClientKey,
                username,
                password = _deviceOptions.MqttPassword,
                server_client_id = _deviceOptions.ServerClientId,
                port = _mqttOptions.Port.ToString(
                    System.Globalization.CultureInfo.InvariantCulture),
                result_device_topic = $"{topicPrefix}device/result/",
                IP = _deviceOptions.Ip,
                order_topic = $"{topicPrefix}order/",
                host = _deviceOptions.Host,
                info_topic = $"{topicPrefix}info/",
                result_server_topic = $"{topicPrefix}server/result/",
                token = _deviceOptions.Token
            }
        });
    }

    private static bool IsValidTopicLevel(string value)
    {
        return !string.IsNullOrWhiteSpace(value) &&
               !value.Contains('/') &&
               !value.Contains('+') &&
               !value.Contains('#');
    }
}