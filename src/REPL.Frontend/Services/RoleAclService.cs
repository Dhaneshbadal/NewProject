using System.Net.Http.Headers;
using System.Net.Http.Json;
using FrontendMqttnet.ViewModels;

namespace FrontendMqttnet.Services
{
    public class RoleAclService
    {
        private readonly HttpClient _httpClient;

        public RoleAclService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        // CREATE
        public async Task<(bool IsSuccess, string Message)>
            CreateRoleAclAsync(
                AddRoleAclViewModel model,
                string token)
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    token);

            var request = new
            {
                topic = model.Topic,
                access = model.Access
            };

            var response =
                await _httpClient.PostAsJsonAsync(
                    $"api/roles/{model.RoleId}/acl",
                    request);

            if (response.IsSuccessStatusCode)
            {
                return (
                    true,
                    "Role ACL created successfully.");
            }

            var error =
                await response.Content.ReadAsStringAsync();

            return (false, error);
        }

        // GET ACL LIST BY ROLE
        public async Task<List<RoleAclResponse>> GetRoleAclsAsync(
            Guid roleId,
            string token)
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    token);

            var response =
                await _httpClient.GetAsync(
                    $"api/roles/{roleId}/acl");

            if (!response.IsSuccessStatusCode)
            {
                return new List<RoleAclResponse>();
            }

            var acls =
                await response.Content
                    .ReadFromJsonAsync<List<RoleAclResponse>>();

            return acls ??
                new List<RoleAclResponse>();
        }

        public async Task<RoleAclResponse?> GetRoleAclAsync(
    Guid aclId,
    string token)
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    token);

            var response =
                await _httpClient.GetAsync(
                    $"api/role-acl/{aclId}");

            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            return await response.Content
                .ReadFromJsonAsync<RoleAclResponse>();
        }

        // UPDATE ACL
        //public async Task<(bool IsSuccess, string Message)>
        //    UpdateRoleAclAsync(
        //        EditRoleAclViewModel model,
        //        string token)
        //{
        //    _httpClient.DefaultRequestHeaders.Authorization =
        //        new AuthenticationHeaderValue(
        //            "Bearer",
        //            token);

        //    var request = new
        //    {
        //        roleId = model.RoleId,
        //        topic = model.Topic,
        //        access = model.Access
        //    };

        //    var response =
        //        await _httpClient.PutAsJsonAsync(
        //            $"api/role-acl/{model.Id}",
        //            request);

        //    if (response.IsSuccessStatusCode)
        //    {
        //        return (
        //            true,
        //            "Role ACL updated successfully.");
        //    }

        //    var error =
        //        await response.Content.ReadAsStringAsync();

        //    return (
        //        false,
        //        error);
        //}

        public async Task<(bool IsSuccess, string Message)>
    UpdateRoleAclAsync(
        EditRoleAclViewModel model,
        string token)
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    token);

            var request = new
            {
                topic = model.Topic,
                access = model.Access
            };

            var response =
                await _httpClient.PutAsJsonAsync(
                    $"api/role-acl/{model.Id}",
                    request);

            if (response.IsSuccessStatusCode)
            {
                return (
                    true,
                    "Role ACL updated successfully.");
            }

            var error =
                await response.Content.ReadAsStringAsync();

            return (
                false,
                error);
        }

        // DELETE
        public async Task<(bool IsSuccess, string Message)>
            DeleteRoleAclAsync(
                Guid id,
                string token)
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    token);

            var response =
                await _httpClient.DeleteAsync(
                    $"api/role-acl/{id}");

            if (response.IsSuccessStatusCode)
            {
                return (
                    true,
                    "Role ACL deleted successfully.");
            }

            var error =
                await response.Content.ReadAsStringAsync();

            return (false, error);
        }
    }
}