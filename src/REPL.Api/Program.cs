using Microsoft.EntityFrameworkCore;
using REPL.Infrastructure.Persistence;
using REPL.Application.Common.Security;
using REPL.Infrastructure.Security;
using REPL.Application.Users;
using REPL.Application.Roles;
using REPL.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using REPL.Api.Bootstrap;
using REPL.Application.Auth.Login;
using REPL.Application.RoleAcls;
using MQTTnet.Server;
using MqttBroker.Options;
using Microsoft.Extensions.Options;
using MqttBroker.Services;
using System.Security.Cryptography.X509Certificates;
using REPL.Api.Services;
using REPL.Application.Common.Messaging;
using System.Security.Claims;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException(
        "JWT Key is not configured.");

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException(
        "JWT Issuer is not configured.");

var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException(
        "JWT Audience is not configured.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtIssuer,

                ValidateAudience = true,
                ValidAudience = jwtAudience,

                ValidateIssuerSigningKey = true,
                IssuerSigningKey =
                    new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtKey)),

                ValidateLifetime = true,

                ClockSkew = TimeSpan.FromSeconds(30),

                RoleClaimType = ClaimTypes.Role,
                NameClaimType = ClaimTypes.Name
            };
    });

builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto |
        ForwardedHeaders.XForwardedHost;
});

var databaseProvider =
    builder.Configuration["DatabaseProvider"]
    ?? throw new InvalidOperationException(
        "DatabaseProvider is not configured.");

builder.Services.AddDbContext<AppDbContext>(options =>
{
    var connectionString =
        builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException(
            "DefaultConnection is not configured.");

    switch (databaseProvider)
    {
        case "PostgreSQL":
            options.UseNpgsql(connectionString);
            break;

        case "SqlServer":
            options.UseSqlServer(connectionString);
            break;

        default:
            throw new InvalidOperationException(
                $"Unsupported database provider: {databaseProvider}");
    }
});

//password hasher
builder.Services.AddScoped<IPasswordHasher, BCryptPasswordHasher>();
builder.Services.AddScoped<ITokenService, JwtTokenService>();

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IRoleRepository, RoleRepository>();
builder.Services.AddScoped<IRoleAclRepository, RoleAclRepository>();

builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<IRoleAclService, RoleAclService>();

builder.Services.AddScoped<AdminBootstrapper>();
builder.Services.AddScoped<LoginHandler>();

//MQTT Broker services
builder.Services.Configure<MqttBrokerOptions>(
    builder.Configuration.GetSection("MqttBroker"));

builder.Services
    .AddOptions<MqttPublisherOptions>()
    .Bind(builder.Configuration.GetSection(
        MqttPublisherOptions.SectionName))
    .Validate(
        options =>
            !string.IsNullOrWhiteSpace(options.ClientId) &&
            !string.IsNullOrWhiteSpace(options.Host),
        "MQTT publisher settings are incomplete.")
    .ValidateOnStart();

builder.Services.AddSingleton<MqttServer>(sp =>
{
    var options = sp
        .GetRequiredService<IOptions<MqttBrokerOptions>>()
        .Value;

    var mqttFactory = new MqttServerFactory();
    var optionsBuilder = new MqttServerOptionsBuilder();

    if (options.UseTls)
    {
        var certificate = X509CertificateLoader.LoadPkcs12FromFile(
            options.CertificatePfxPath,
            options.CertificatePassword,
            X509KeyStorageFlags.MachineKeySet |
            X509KeyStorageFlags.PersistKeySet);

        optionsBuilder
            .WithoutDefaultEndpoint()
            .WithEncryptedEndpoint()
            .WithEncryptedEndpointPort(options.Port)
            .WithEncryptionCertificate(certificate);
    }
    else
    {
        optionsBuilder
            .WithDefaultEndpoint()
            .WithDefaultEndpointPort(options.Port);
    }

    return mqttFactory.CreateMqttServer(
        optionsBuilder.Build());
});

builder.Services.AddSingleton<IMqttBroker, MqttBroker.Services.MqttBroker>();
builder.Services.AddSingleton<IAuthenticationService, AuthenticationService>();
builder.Services.AddSingleton<IACLService, ACLService>();
builder.Services.AddSingleton<ITopicTemplateResolver, TopicTemplateResolver>();
builder.Services.AddSingleton<IClientConnectionManager, ConnectionManager>();
builder.Services.AddSingleton<MqttPublisherService>();
builder.Services.AddSingleton<IMqttMessagePublisher>(
    sp => sp.GetRequiredService<MqttPublisherService>());
builder.Services.AddSingleton<IDeviceCommandService, DeviceCommandService>();
builder.Services.AddHostedService<MqttBrokerHostedService>();
builder.Services.AddHostedService(
    sp => sp.GetRequiredService<MqttPublisherService>());
builder.Services.AddSingleton<DeviceSignatureService>();

builder.Services
    .AddOptions<DeviceAuthenticationOptions>()
    .Bind(builder.Configuration.GetSection(
        DeviceAuthenticationOptions.SectionName))
    .Validate(
        options =>
            !string.IsNullOrWhiteSpace(options.ClientKey) &&
            !string.IsNullOrWhiteSpace(options.MqttPassword) &&
            !string.IsNullOrWhiteSpace(options.DeviceRoleName) &&
            !string.IsNullOrWhiteSpace(options.Token) &&
            !string.IsNullOrWhiteSpace(options.Ip) &&
            !string.IsNullOrWhiteSpace(options.Host) &&
            !string.IsNullOrWhiteSpace(options.ServerClientId),
        "Device authentication MQTT settings are incomplete.")
    .ValidateOnStart();

builder.Services
    .AddOptions<DeviceEmployeeOptions>()
    .Bind(builder.Configuration.GetSection(
        DeviceEmployeeOptions.SectionName))
    .Validate(
        options =>
            !string.IsNullOrWhiteSpace(options.EmployeeId) &&
            !string.IsNullOrWhiteSpace(options.EmployeeNumberId) &&
            !string.IsNullOrWhiteSpace(options.EmployeeName) &&
            !string.IsNullOrWhiteSpace(options.FaceType) &&
            !string.IsNullOrWhiteSpace(options.EmployeePhotoWay) &&
            !string.IsNullOrWhiteSpace(options.ImagePath) &&
            (string.IsNullOrWhiteSpace(options.PublicBaseUrl) ||
             Uri.TryCreate(
                 options.PublicBaseUrl,
                 UriKind.Absolute,
                 out var publicBaseUri) &&
             publicBaseUri.Scheme is "http" or "https"),
        "Device employee settings are incomplete or invalid.")
    .ValidateOnStart();

var app = builder.Build();

app.UseForwardedHeaders();

var employeeAssetsPath =
    Path.Combine(app.Environment.ContentRootPath, "assets");

if (Directory.Exists(employeeAssetsPath))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(employeeAssetsPath),
        RequestPath = "/assets"
    });
}

using (var scope = app.Services.CreateScope())
{
    var bootstrapper =
        scope.ServiceProvider
            .GetRequiredService<AdminBootstrapper>();

    await bootstrapper.EnsureAdminAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();


app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}