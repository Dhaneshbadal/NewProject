using MqttBroker;
using MqttBroker.Options;
using MqttBroker.Services;
using Microsoft.Extensions.Options;
using MQTTnet.Server;
using System.Security.Cryptography.X509Certificates;
using Microsoft.EntityFrameworkCore;
using REPL.Infrastructure.Persistence;
using REPL.Application.Common.Security;
using REPL.Infrastructure.Security;
using REPL.Application.Users;
using REPL.Application.Roles;
using REPL.Application.RoleAcls;
using REPL.Infrastructure.Persistence.Repositories;
using REPL.Application.Common.Messaging;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString(
            "DefaultConnection")));

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IRoleRepository, RoleRepository>();
builder.Services.AddScoped<IRoleAclRepository, RoleAclRepository>();

builder.Services.AddScoped<IPasswordHasher, BCryptPasswordHasher>();

builder.Services.Configure<MqttBrokerOptions>(
    builder.Configuration.GetSection("MqttBroker"));

builder.Services.AddSingleton<MqttServer>(sp =>
{
    var options = sp
        .GetRequiredService<IOptions<MqttBrokerOptions>>()
        .Value;

    var mqttFactory = new MqttServerFactory();
    var optionsBuilder = new MqttServerOptionsBuilder();

    if (options.UseTls)
    {
        var certificate = X509Certificate2.CreateFromPemFile(
            options.CertificatePath,
            options.PrivateKeyPath);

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




builder.Services.AddHostedService<Worker>();

var host = builder.Build();

await host.RunAsync();