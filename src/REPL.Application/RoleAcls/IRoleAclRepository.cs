using REPL.Domain.Entities;

namespace REPL.Application.RoleAcls;

public interface IRoleAclRepository
{
    Task<RoleAcl?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RoleAcl>> GetByRoleIdAsync(
        Guid roleId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(
        Guid roleId,
        string topic,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default);
        
    Task<bool> ExistsAsync(
        Guid roleId,
        string topic,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        RoleAcl roleAcl,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        RoleAcl roleAcl,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        RoleAcl roleAcl,
        CancellationToken cancellationToken = default);
}