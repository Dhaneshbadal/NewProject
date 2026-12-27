using Microsoft.EntityFrameworkCore;
using REPL.Application.Roles;
using REPL.Domain.Entities;

namespace REPL.Infrastructure.Persistence.Repositories;

public class RoleRepository : IRoleRepository
{
    private readonly AppDbContext _dbContext;

    public RoleRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Role?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Roles
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);
    }

    public async Task<Role?> GetByNameAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Roles
            .FirstOrDefaultAsync(
                x => x.Name == name,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Role>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Roles
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsByNameAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Roles
            .AnyAsync(
                x => x.Name == name,
                cancellationToken);
    }

    public async Task AddAsync(
        Role role,
        CancellationToken cancellationToken = default)
    {
        await _dbContext.Roles.AddAsync(
            role,
            cancellationToken);

        await _dbContext.SaveChangesAsync(
            cancellationToken);
    }

    public async Task<bool> ExistsAsync(
        Guid roleId,
        string topic,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.RoleAcls
            .AnyAsync(
                x =>
                    x.RoleId == roleId &&
                    x.Topic == topic &&
                    (!excludeId.HasValue || x.Id != excludeId.Value),
                cancellationToken);
    }

    public async Task UpdateAsync(
        Role role,
        CancellationToken cancellationToken = default)
    {
        _dbContext.Roles.Update(role);

        await _dbContext.SaveChangesAsync(
            cancellationToken);
    }

    public async Task DeleteAsync(
        Role role,
        CancellationToken cancellationToken = default)
    {
        _dbContext.Roles.Remove(role);

        await _dbContext.SaveChangesAsync(
            cancellationToken);
    }

    public async Task<IReadOnlyList<Role>> GetByCreatedByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Roles
            .AsNoTracking()
            .Where(x => x.CreatedByUserId == userId)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }
}