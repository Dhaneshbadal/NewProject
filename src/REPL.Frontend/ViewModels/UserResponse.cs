namespace FrontendMqttnet.ViewModels
{
    public class UserResponse
    {
        public Guid Id { get; set; }

        public string Username { get; set; } = string.Empty;

        public string RoleName { get; set; } = string.Empty;

        public Guid? HierarchyId { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}