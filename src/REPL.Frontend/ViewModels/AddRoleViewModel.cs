using System.ComponentModel.DataAnnotations;

namespace FrontendMqttnet.ViewModels
{
    public class AddRoleViewModel
    {
        [Required(ErrorMessage = "Role name is required.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Role description is required.")]
        public string Description { get; set; } = string.Empty;
    }
}