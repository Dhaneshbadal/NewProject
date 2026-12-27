using REPL.Domain.Entities;

namespace REPL.Application.Users;

public interface IUserService
{
    Task<User?> GetByIdAsync(
        Guid currentUserId,
        Guid id,
        CancellationToken cancellationToken = default);

    Task<User?> GetByUsernameAsync(
        string username,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<User>> GetAllAsync(
        Guid currentUserId,
        CancellationToken cancellationToken = default);

    Task<User> CreateAsync(
        Guid currentUserId,
        string username,
        string password,
        string roleName,
        string? hierarchyUsername,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        Guid currentUserId,
        Guid id,
        string username,
        string? password,
        string roleName,
        string? hierarchyUsername,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid currentUserId,
        Guid id,
        CancellationToken cancellationToken = default);
}