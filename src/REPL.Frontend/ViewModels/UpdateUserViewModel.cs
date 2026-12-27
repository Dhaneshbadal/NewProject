namespace FrontendMqttnet.ViewModels
{
    public class UpdateUserViewModel
    {
        public Guid Id { get; set; }

        public string Username { get; set; } = string.Empty;

        public string? Password { get; set; }

        public string RoleName { get; set; } = string.Empty;

        public string? HierarchyUsername { get; set; }
    }
}