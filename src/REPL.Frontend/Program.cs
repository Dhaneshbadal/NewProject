using FrontendMqttnet.Services;

namespace FrontendMqttnet
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews();

            // Get API Base URL from appsettings.json
            var apiBaseUrl =
                builder.Configuration["ApiSettings:BaseUrl"]!;
            builder.Services.AddHttpClient<LoginService>((serviceProvider, client) =>
            {
                var configuration = serviceProvider.GetRequiredService<IConfiguration>();

                //var baseUrl = configuration["ApiSettings:BaseUrl"];

                client.BaseAddress = new Uri(apiBaseUrl);
            });
            builder.Services.AddHttpClient<UserService>(client =>
            {
                client.BaseAddress = new Uri(apiBaseUrl
                //builder.Configuration["ApiSettings:BaseUrl"]!
                );
                client.Timeout = Timeout.InfiniteTimeSpan;
            });
            builder.Services.AddHttpClient<RoleService>(client =>
            {
                client.BaseAddress = new Uri(apiBaseUrl);
            });
            builder.Services.AddHttpClient<RoleAclService>(client =>
            {
                client.BaseAddress = new Uri(apiBaseUrl);
            });
            builder.Services.AddHttpClient<ClientService>(client => { client.BaseAddress = new Uri(apiBaseUrl); });

            builder.Services.AddSession();
            var app = builder.Build();

            
            app.UseSession();
            app.UseHttpsRedirection();
            app.UseRouting();

            app.UseAuthorization();

            app.MapStaticAssets();
            app.UseStaticFiles();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Login}/{action=Login}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}
