using FrontendMqttnet.ViewModels;

public class AddRoleAclPageViewModel
{
    public AddRoleAclViewModel Acl { get; set; }
        = new();

    public List<RoleViewModel> Roles { get; set; }
        = new();
}