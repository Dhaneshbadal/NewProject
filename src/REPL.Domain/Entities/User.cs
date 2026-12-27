namespace REPL.Domain.Entities;

public class User
{
    public Guid Id { get; private set; }

    public string Username { get; private set; } = null!;

    public string PasswordHash { get; private set; } = null!;

    public Guid? HierarchyId { get; private set; }

    public Guid RoleId { get; private set; }

    public Role Role { get; private set; } = null!;

    public DateTime CreatedAt { get; private set; }

    private User()
    {
    }

    public User(
        string username,
        string passwordHash,
        Guid roleId,
        Guid? hierarchyId = null)
    {
        Id = Guid.NewGuid();
        Username = username;
        PasswordHash = passwordHash;
        RoleId = roleId;
        HierarchyId = hierarchyId;
        CreatedAt = DateTime.UtcNow;
    }

    public void UpdateProfile(
        string username,
        Guid roleId,
        Guid? hierarchyId)
    {
        Username = username;
        RoleId = roleId;
        HierarchyId = hierarchyId;
    }

    public void ChangePassword(
        string passwordHash)
    {
        PasswordHash = passwordHash;
    }
}