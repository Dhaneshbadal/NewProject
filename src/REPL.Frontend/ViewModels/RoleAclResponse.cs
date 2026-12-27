using System;

namespace FrontendMqttnet.ViewModels
{
    public class RoleAclResponse
    {
        public Guid Id { get; set; }

        public Guid RoleId { get; set; }

        public string Topic { get; set; } = string.Empty;

        public MqttAclAccess Access { get; set; }
    }
}