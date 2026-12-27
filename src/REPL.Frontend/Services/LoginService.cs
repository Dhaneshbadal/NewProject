using FrontendMqttnet.ViewModels;

namespace FrontendMqttnet.Services
{
    public class LoginService
    {
        private readonly HttpClient _httpClient;

        public LoginService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<LoginResponse?> LoginAsync(
            LoginViewModel model)
        {
            var response = await _httpClient.PostAsJsonAsync(
                "api/auth/login",
                model);

            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            return await response.Content
                .ReadFromJsonAsync<LoginResponse>();
        }
    }
}
