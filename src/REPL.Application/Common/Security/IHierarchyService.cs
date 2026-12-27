namespace REPL.Application.Common.Security;

public interface IHierarchyService
{
    Task<bool> CanManageUserAsync(
        Guid currentUserId,
        Guid targetUserId,
        CancellationToken cancellationToken = default);

    Task<bool> IsInHierarchyAsync(
        Guid ancestorUserId,
        Guid userId,
        CancellationToken cancellationToken = default);
}