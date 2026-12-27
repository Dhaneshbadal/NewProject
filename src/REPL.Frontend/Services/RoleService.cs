using System.Net.Http.Headers;
using System.Net.Http.Json;
using FrontendMqttnet.ViewModels;

namespace FrontendMqttnet.Services
{
    public class RoleService
    {
        private readonly HttpClient _httpClient;

        public RoleService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<HttpResponseMessage> CreateRoleAsync(
            AddRoleViewModel model,
            string token)
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    token);

            var response =
                await _httpClient.PostAsJsonAsync(
                    "api/roles",
                    model);

            return response;
        }
        public async Task<List<RoleViewModel>> GetRolesAsync(string token)
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.GetAsync("api/roles");

            if (!response.IsSuccessStatusCode)
                return new List<RoleViewModel>();

            var roles = await response.Content
                .ReadFromJsonAsync<List<RoleViewModel>>();

            return roles ?? new List<RoleViewModel>();
        }
        public async Task<RoleViewModel?> GetRoleByIdAsync(
    Guid roleId,
    string token)
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    token);

            var response = await _httpClient.GetAsync(
                $"api/roles/{roleId}");

            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content
                .ReadFromJsonAsync<RoleViewModel>();
        }
        public async Task<bool> UpdateRoleAsync(
    UpdateRoleViewModel model,
    string token)
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    token);

            var response = await _httpClient.PutAsJsonAsync(
                $"api/roles/{model.RoleId}",
                model);

            return response.IsSuccessStatusCode;
        }
        public async Task<HttpResponseMessage> DeleteRoleAsync(
    Guid roleId,
    string token)
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    token);

            return await _httpClient.DeleteAsync(
                $"api/roles/{roleId}");
        }
    }
}