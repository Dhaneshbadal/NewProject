using REPL.Domain.Entities;

namespace REPL.Application.Roles;

public interface IRoleRepository
{
    Task<Role?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Role?> GetByNameAsync(
        string name,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Role>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByNameAsync(
        string name,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Role role,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        Role role,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Role role,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Role>> GetByCreatedByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}