using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using UserManager.Services;

namespace UserManager.Tests.Integration;

public class UserManagerWebApplicationFactory : WebApplicationFactory<Program>
{
    public Mock<IUserService> UserService { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing"); // No admin bootstrap or local User Secrets needed.
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Port=5432;Database=UnusedTests;Username=test;Password=test",
                ["JwtSettings:SecretKey"] = "TestOnlyVeryLongSymmetricJwtSecretKey1234567890",
                ["JwtSettings:Issuer"] = "UserManager",
                ["JwtSettings:Audience"] = "UserManagerApiUsers",
                ["JwtSettings:ExpireMinutes"] = "60"
            });
        });
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IUserService>();
            services.AddScoped(_ => UserService.Object);

            // Override JWT in existing CRUD integration tests: authenticate as Admin.
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = "Test";
                options.DefaultChallengeScheme = "Test";
                options.DefaultScheme = "Test";
            }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
        });
    }
}
