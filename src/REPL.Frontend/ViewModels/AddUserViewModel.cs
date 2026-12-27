using System.ComponentModel.DataAnnotations;

namespace FrontendMqttnet.ViewModels
{
    public class AddUserViewModel
    {
        [Required(ErrorMessage = "Username is required.")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Role is required.")]
        public string RoleName { get; set; } = string.Empty;
        public string? HierarchyUsername { get; set; } = string.Empty;
    }
}