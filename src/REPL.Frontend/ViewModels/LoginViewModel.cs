using System.ComponentModel.DataAnnotations;

namespace FrontendMqttnet.ViewModels
{
    public class LoginViewModel
    {
        [Required]
        public string UserName{ get; set; }= string.Empty;
    [Required]
        public string Password { get; set; } = string.Empty;
        //public Guid RoleId{ get; set; }
    }
}
