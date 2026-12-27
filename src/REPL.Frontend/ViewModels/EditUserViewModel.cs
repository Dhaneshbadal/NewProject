namespace FrontendMqttnet.ViewModels
{
    public class EditUserViewModel
    {
        public Guid Id { get; set; }

        public string Username { get; set; } = string.Empty;

        public string Role { get; set; } = string.Empty;

        public Guid? HierarchyId { get; set; }

        public DateTime CreatedAt { get; set; }

        public string? Password { get; set; }
    }
}