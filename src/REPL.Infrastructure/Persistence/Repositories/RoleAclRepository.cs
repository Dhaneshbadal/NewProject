using Microsoft.EntityFrameworkCore;
using REPL.Application.RoleAcls;
using REPL.Domain.Entities;

namespace REPL.Infrastructure.Persistence.Repositories;

public sealed class RoleAclRepository : IRoleAclRepository
{
    private readonly AppDbContext _dbContext;

    public RoleAclRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<RoleAcl?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.RoleAcls
            .Include(x => x.Role)
            .FirstOrDefaultAsync(
                x => x.Id == id,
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

    public async Task<IReadOnlyList<RoleAcl>> GetByRoleIdAsync(
        Guid roleId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.RoleAcls
            .Where(x => x.RoleId == roleId)
            .OrderBy(x => x.Topic)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ExistsAsync(
        Guid roleId,
        string topic,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.RoleAcls
            .AnyAsync(
                x =>
                    x.RoleId == roleId &&
                    x.Topic == topic,
                cancellationToken);
    }

    public async Task AddAsync(
        RoleAcl roleAcl,
        CancellationToken cancellationToken = default)
    {
        await _dbContext.RoleAcls.AddAsync(
            roleAcl,
            cancellationToken);

        await _dbContext.SaveChangesAsync(
            cancellationToken);
    }

    public async Task UpdateAsync(
        RoleAcl roleAcl,
        CancellationToken cancellationToken = default)
    {
        _dbContext.RoleAcls.Update(roleAcl);

        await _dbContext.SaveChangesAsync(
            cancellationToken);
    }

    public async Task DeleteAsync(
        RoleAcl roleAcl,
        CancellationToken cancellationToken = default)
    {
        _dbContext.RoleAcls.Remove(roleAcl);

        await _dbContext.SaveChangesAsync(
            cancellationToken);
    }
}