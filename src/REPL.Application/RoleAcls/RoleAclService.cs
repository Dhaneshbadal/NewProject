using REPL.Application.Roles;
using REPL.Domain.Entities;
using REPL.Domain.Enums;
using REPL.Application.Common.Messaging;

namespace REPL.Application.RoleAcls;

public sealed class RoleAclService : IRoleAclService
{
    private readonly IRoleAclRepository _roleAclRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IClientConnectionManager _connectionManager;

    public RoleAclService(
        IRoleAclRepository roleAclRepository,
        IRoleRepository roleRepository,
        IClientConnectionManager connectionManager)
    {
        _roleAclRepository = roleAclRepository;
        _roleRepository = roleRepository;
        _connectionManager = connectionManager;
    }

    public async Task<IReadOnlyList<RoleAcl>> GetByRoleIdAsync(
        Guid roleId,
        CancellationToken cancellationToken = default)
    {
        var role =
            await _roleRepository.GetByIdAsync(
                roleId,
                cancellationToken);

        if (role is null)
        {
            throw new InvalidOperationException(
                "Role not found.");
        }

        return await _roleAclRepository.GetByRoleIdAsync(
            roleId,
            cancellationToken);
    }

    public async Task<RoleAcl?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _roleAclRepository.GetByIdAsync(
            id,
            cancellationToken);
    }

    public async Task<RoleAcl> CreateAsync(
        Guid roleId,
        string topic,
        MqttAclAccess access,
        CancellationToken cancellationToken = default)
    {
        var role =
            await _roleRepository.GetByIdAsync(
                roleId,
                cancellationToken);

        if (role is null)
        {
            throw new InvalidOperationException(
                "Role not found.");
        }

        if (string.IsNullOrWhiteSpace(topic))
        {
            throw new InvalidOperationException(
                "Topic cannot be empty.");
        }

        topic = topic.Trim();

        var exists =
            await _roleAclRepository.ExistsAsync(
                roleId,
                topic,
                cancellationToken);

        if (exists)
        {
            throw new InvalidOperationException(
                "An ACL for this topic already exists for this role.");
        }

        var roleAcl = new RoleAcl(
            roleId,
            topic,
            access);

        await _roleAclRepository.AddAsync(
            roleAcl,
            cancellationToken);
        
        await _connectionManager.DisconnectUsersByRoleAsync(roleId);

        return roleAcl;
    }

    public async Task UpdateAsync(
        Guid id,
        string topic,
        MqttAclAccess access,
        CancellationToken cancellationToken = default)
    {
        var roleAcl =
            await _roleAclRepository.GetByIdAsync(
                id,
                cancellationToken);

        if (roleAcl is null)
        {
            throw new InvalidOperationException(
                "Role ACL not found.");
        }

        if (string.IsNullOrWhiteSpace(topic))
        {
            throw new InvalidOperationException(
                "Topic cannot be empty.");
        }

        topic = topic.Trim();

        var duplicate =
            await _roleAclRepository.ExistsAsync(
                roleAcl.RoleId,
                topic,
                id,
                cancellationToken);

        if (duplicate)
        {
            throw new InvalidOperationException(
                "An ACL for this topic already exists for this role.");
        }
        var roleId = roleAcl.RoleId;
        roleAcl.Update(
            topic,
            access);

        await _roleAclRepository.UpdateAsync(
            roleAcl,
            cancellationToken);

        await _connectionManager.DisconnectUsersByRoleAsync(roleId);
    }

    public async Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var roleAcl =
            await _roleAclRepository.GetByIdAsync(
                id,
                cancellationToken);

        if (roleAcl is null)
        {
            throw new InvalidOperationException(
                "Role ACL not found.");
        }

        var roleId = roleAcl.RoleId;

        await _roleAclRepository.DeleteAsync(
            roleAcl,
            cancellationToken);
        
        await _connectionManager.DisconnectUsersByRoleAsync(roleId);
    }
}