using REPL.Domain.Enums;

namespace REPL.Domain.Entities;

public class RoleAcl
{
    public Guid Id { get; private set; }

    public Guid RoleId { get; private set; }

    public string Topic { get; private set; } = null!;

    public MqttAclAccess Access { get; private set; }

    public Role Role { get; private set; } = null!;

    private RoleAcl()
    {
    }

// using full name Access Control List
    public RoleAcl(
        Guid roleId,
        string topic,
        MqttAclAccess access)
    {
        Id = Guid.NewGuid();
        RoleId = roleId;
        Topic = topic;
        Access = access;
    }

    public void Update(
        string topic,
        MqttAclAccess access)
    {
        Topic = topic;
        Access = access;
    }
}