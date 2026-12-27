using System.Net.Http.Headers;
using System.Net.Http.Json;
using FrontendMqttnet.ViewModels;

namespace FrontendMqttnet.Services
{
    public class UserService
    {
        private readonly HttpClient _httpClient;

        public UserService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        //// Add User
        //public async Task<(bool Success, string Message)> AddUserAsync(
        //    AddUserViewModel model,
        //    string token)
        //{
        //    _httpClient.DefaultRequestHeaders.Authorization =
        //        new AuthenticationHeaderValue(
        //            "Bearer",
        //            token);

        //    var response = await _httpClient.PostAsJsonAsync(
        //        "api/users",
        //        model);

        //    var responseBody =
        //        await response.Content.ReadAsStringAsync();


        //    return (false, string.IsNullOrWhiteSpace(responseBody) ? $"API returned {(int)response.StatusCode} {response.StatusCode}" : responseBody);
        //}
// Add User
public async Task<(bool Success, string Message)> AddUserAsync(
    AddUserViewModel model,
    string token)
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var request = new
            {
                username = model.Username,
                password = model.Password,
                roleName = model.RoleName,
                hierarchyUsername = model.HierarchyUsername
            };

            var response = await _httpClient.PostAsJsonAsync(
                "api/users",
                request);

            var responseBody =
                await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                return (true, "User added successfully.");
            }

            return (
                false,
                string.IsNullOrWhiteSpace(responseBody)
                    ? $"API returned {(int)response.StatusCode} {response.StatusCode}"
                    : responseBody
            );
        }

        // Get All Users
        public async Task<List<UserResponse>> GetAllUsersAsync(
            string token)
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    token);

            var response = await _httpClient.GetAsync(
                "api/users");

            var responseBody =
                await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return new List<UserResponse>();
            }

            var users =
                await response.Content
                    .ReadFromJsonAsync<List<UserResponse>>();

            return users ?? new List<UserResponse>();
        }
        public async Task<EditUserViewModel?> GetUserByIdAsync(
    Guid id,
    string token)
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    token);

            var response = await _httpClient.GetAsync(
                $"api/users/{id}");

            var responseBody =
                await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            return await response.Content
                .ReadFromJsonAsync<EditUserViewModel>();
        }
        // Update User
        // Update User
        public async Task<(bool Success, string Message)> UpdateUserAsync(
            UpdateUserViewModel model,
            string token)
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.PutAsJsonAsync(
                $"api/users/{model.Id}",
                model);

            var responseBody = await response.Content.ReadAsStringAsync();

            // Log BEFORE returning
            Console.WriteLine($"PUT status: {(int)response.StatusCode} body: {responseBody}");

            if (response.IsSuccessStatusCode)
            {
                return (true, "User updated successfully.");
            }

            return (
                false,
                string.IsNullOrWhiteSpace(responseBody)
                    ? $"API returned {(int)response.StatusCode} {response.StatusCode}"
                    : responseBody
            );
        }
        public async Task<bool> DeleteUserAsync(
    Guid id,
    string token)
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    token);

            var response = await _httpClient.DeleteAsync(
                $"api/users/{id}");

            var responseBody =
                await response.Content.ReadAsStringAsync();

            return response.IsSuccessStatusCode;
        }
    }
}