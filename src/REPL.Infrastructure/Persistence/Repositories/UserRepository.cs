using Microsoft.EntityFrameworkCore;
using REPL.Application.Users;
using REPL.Domain.Entities;

namespace REPL.Infrastructure.Persistence.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly AppDbContext _dbContext;

    public UserRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<User?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Users
            .Include(x => x.Role)
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);
    }

    public Task<User?> GetByUsernameAsync(
        string username,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Users
            .Include(x => x.Role)
            .FirstOrDefaultAsync(
                x => x.Username == username,
                cancellationToken);
    }

    public async Task<IReadOnlyList<User>> GetByRoleIdAsync(
        Guid roleId)
    {
        return await _dbContext.Users
            .Where(x => x.RoleId == roleId)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<User>> GetDescendantsIncludingSelfAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users
            .FromSqlInterpolated($"""
                WITH RECURSIVE descendants AS
                (
                    SELECT *
                    FROM "Users"
                    WHERE "Id" = {userId}

                    UNION ALL

                    SELECT child.*
                    FROM "Users" child
                    INNER JOIN descendants parent
                        ON child."HierarchyId" = parent."Id"
                )
                SELECT *
                FROM descendants
                """)
            .Include(x => x.Role)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }
    public async Task<IReadOnlyList<User>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users
            .Include(x => x.Role)
            .OrderBy(x => x.Username)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ExistsByUsernameAsync(
        string username,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Users
            .AnyAsync(
                x => x.Username == username,
                cancellationToken);
    }

    public Task<bool> ExistsByRoleIdAsync(
        Guid roleId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Users
            .AnyAsync(
                x => x.RoleId == roleId,
                cancellationToken);
    }

    public async Task AddAsync(
        User user,
        CancellationToken cancellationToken = default)
    {
        await _dbContext.Users.AddAsync(
            user,
            cancellationToken);

        await _dbContext.SaveChangesAsync(
            cancellationToken);
    }

    public async Task UpdateAsync(
        User user,
        CancellationToken cancellationToken = default)
    {
        _dbContext.Users.Update(user);

        await _dbContext.SaveChangesAsync(
            cancellationToken);
    }

    public async Task DeleteAsync(
        User user,
        CancellationToken cancellationToken = default)
    {
        _dbContext.Users.Remove(user);

        await _dbContext.SaveChangesAsync(
            cancellationToken);
    }
}