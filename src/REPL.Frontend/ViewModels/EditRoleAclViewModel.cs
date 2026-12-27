using System.ComponentModel.DataAnnotations;

namespace FrontendMqttnet.ViewModels
{
    public class EditRoleAclViewModel
    {
        public Guid Id { get; set; }

        public Guid RoleId { get; set; }

        [Required(ErrorMessage = "Please enter a topic.")]
        public string Topic { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select access.")]
        public MqttAclAccess Access { get; set; }
    }
}