using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using UserManager.DTO;
using UserManager.Models;
using UserManager.Services;

namespace UserManager.Tests.Integration;

public class JwtAuthorizationIntegrationTests : IClassFixture<JwtAuthorizationWebApplicationFactory>
{
    private readonly JwtAuthorizationWebApplicationFactory _factory;

    public JwtAuthorizationIntegrationTests(JwtAuthorizationWebApplicationFactory factory)
    {
        _factory = factory;
        _factory.UserService.Reset();
    }

    private HttpClient ClientWithRole(string role)
    {
        var tokenService = _factory.Services.GetRequiredService<ITokenService>();
        var account = new AppUser
        {
            Id = Guid.NewGuid(),
            Email = "jwt-test@example.test",
            UserName = "jwt-test@example.test",
            FullName = "JWT Test"
        };
        var token = tokenService.CreateToken(account, [role]);
        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    [Fact]
    public async Task GetUsers_WithoutToken_Returns401()
    {
        using var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        { BaseAddress = new Uri("https://localhost") });
        var response = await client.GetAsync("/api/Users");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetUsers_WithUserToken_Returns200()
    {
        _factory.UserService.Setup(s => s.GetUsersAsync())
            .ReturnsAsync(new List<UserDTO>());
        using var client = ClientWithRole("User");
        var response = await client.GetAsync("/api/Users");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Delete_WithUserToken_Returns403()
    {
        using var client = ClientWithRole("User");
        var response = await client.DeleteAsync($"/api/Users/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AdminDashboard_WithUserToken_Returns403()
    {
        using var client = ClientWithRole("User");
        var response = await client.GetAsync("/api/Profile/admin-dashboard");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AdminDashboard_WithAdminToken_Returns200()
    {
        using var client = ClientWithRole("Admin");
        var response = await client.GetAsync("/api/Profile/admin-dashboard");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
