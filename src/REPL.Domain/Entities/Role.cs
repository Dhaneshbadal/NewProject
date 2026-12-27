namespace REPL.Domain.Entities;

public class Role
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }

    public Guid? CreatedByUserId { get; private set; }
    public User? CreatedByUser { get; private set; }

    public ICollection<User> Users { get; private set; } = new List<User>();
    public ICollection<RoleAcl> Acls { get; private set; } = new List<RoleAcl>();

    private Role() {}

    public Role(
        string name,
        Guid? createdByUserId,
        string? description = null)
    {
        Id = Guid.NewGuid();
        Name = name;
        Description = description;
        CreatedByUserId = createdByUserId;
    }

    public void Update(
        string name,
        string? description)
    {
        Name = name;
        Description = description;
    }
}