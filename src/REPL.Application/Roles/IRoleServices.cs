using REPL.Domain.Entities;

namespace REPL.Application.Roles;

public interface IRoleService
{
    Task<Role?> GetByIdAsync(
        Guid currentUserId,
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Role?> GetByNameAsync(
        string name,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Role>> GetAllAsync(
        Guid currentUserId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Role>> GetCreatedByUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<Role> CreateAsync(
        Guid currentUserId,
        string name,
        string? description,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        Guid currentUserId,
        Guid id,
        string name,
        string? description,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid currentUserId,
        Guid id,
        CancellationToken cancellationToken = default);
}