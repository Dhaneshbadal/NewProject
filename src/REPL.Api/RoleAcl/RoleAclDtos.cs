using REPL.Domain.Enums;

namespace REPL.Api.RoleAcls;

public sealed record CreateRoleAclRequest(
    string Topic,
    MqttAclAccess Access);

public sealed record UpdateRoleAclRequest(
    string Topic,
    MqttAclAccess Access);

public sealed record RoleAclResponse(
    Guid Id,
    Guid RoleId,
    string Topic,
    MqttAclAccess Access);