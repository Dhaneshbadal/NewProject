using System.Data;

namespace FrontendMqttnet.ViewModels
{
    public class RoleViewModel
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }
    }
}
