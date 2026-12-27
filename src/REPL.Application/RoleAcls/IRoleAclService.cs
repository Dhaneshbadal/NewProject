using REPL.Domain.Entities;
using REPL.Domain.Enums;

namespace REPL.Application.RoleAcls;

public interface IRoleAclService
{
    Task<IReadOnlyList<RoleAcl>> GetByRoleIdAsync(
        Guid roleId,
        CancellationToken cancellationToken = default);

    Task<RoleAcl?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<RoleAcl> CreateAsync(
        Guid roleId,
        string topic,
        MqttAclAccess access,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        Guid id,
        string topic,
        MqttAclAccess access,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}