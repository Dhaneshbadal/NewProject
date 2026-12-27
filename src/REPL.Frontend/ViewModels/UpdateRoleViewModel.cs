using System.ComponentModel.DataAnnotations;

namespace FrontendMqttnet.ViewModels
{
    public class UpdateRoleViewModel
    {
        public Guid RoleId { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }
    }
}