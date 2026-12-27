using Microsoft.Extensions.Configuration;
using REPL.Application.Common.Security;
using REPL.Application.Users;
using REPL.Application.Roles;
using REPL.Domain.Entities;

namespace REPL.Api.Bootstrap;

public sealed class AdminBootstrapper
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IConfiguration _configuration;

    public AdminBootstrapper(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IPasswordHasher passwordHasher,
        IConfiguration configuration)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _passwordHasher = passwordHasher;
        _configuration = configuration;
    }

    public async Task EnsureAdminAsync(
        CancellationToken cancellationToken = default)
    {
        var username =
            _configuration["BootstrapAdmin:Username"];

        var password =
            _configuration["BootstrapAdmin:Password"];

        if (string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Bootstrap admin credentials are not configured.");
        }

        var roleName =
            _configuration["BootstrapAdmin:role"];

        var roleDescription =
            _configuration["BootstrapAdmin:description"];
        var deviceRoleName =
            _configuration["DeviceAuthentication:DeviceRoleName"];

        if (string.IsNullOrWhiteSpace(roleName) ||
            string.IsNullOrWhiteSpace(roleDescription) ||
            string.IsNullOrWhiteSpace(deviceRoleName))
        {
            throw new InvalidOperationException(
                "Bootstrap admin or device role is not configured.");
        }

        // ---------------------------------------------------------
        // Create the Admin role if it doesn't exist.
        // ---------------------------------------------------------

        var role =
            await _roleRepository.GetByNameAsync(
                roleName,
                cancellationToken);

        if (role is null)
        {
            role = new Role(
                roleName,
                null,
                roleDescription);

            await _roleRepository.AddAsync(
                role,
                cancellationToken);
        }

        var deviceRole =
            await _roleRepository.GetByNameAsync(
                deviceRoleName,
                cancellationToken);

        if (deviceRole is null)
        {
            deviceRole = new Role(
                deviceRoleName,
                null,
                "Role assigned to validated MQTT devices.");

            await _roleRepository.AddAsync(
                deviceRole,
                cancellationToken);
        }

        // ---------------------------------------------------------
        // Create the Admin user if it doesn't exist.
        // ---------------------------------------------------------

        var existingUser =
            await _userRepository.GetByUsernameAsync(
                username,
                cancellationToken);

        if (existingUser is not null)
        {
            return;
        }

        var passwordHash =
            _passwordHasher.Hash(password);

        var admin = new User(
            username,
            passwordHash,
            role.Id,
            null);

        await _userRepository.AddAsync(
            admin,
            cancellationToken);
    }
}