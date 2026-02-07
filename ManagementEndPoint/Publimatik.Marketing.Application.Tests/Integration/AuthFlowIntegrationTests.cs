using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Publimatik.Marketing.Application.Tests.Integration;

public class AuthFlowIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public AuthFlowIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(_ => { });
    }

    [Fact]
    public async Task Login_Refresh_Logout_Flow_Works()
    {
        var client = _factory.CreateClient();
        // 1. Register
        var registerResp = await client.PostAsJsonAsync("/api/auth/register", new { Email = "int@test.com", Password = "Passw0rd!123", Name = "Int" });
        registerResp.IsSuccessStatusCode.Should().BeTrue();
        var regJson = await registerResp.Content.ReadFromJsonAsync<dynamic>();
        string? token = regJson?.token;
        string? refresh = regJson?.refreshToken;
        token.Should().NotBeNull();
        refresh.Should().NotBeNull();
        // 2. Refresh
        var refreshResp = await client.PostAsJsonAsync("/api/auth/refresh", new { Token = token, RefreshToken = refresh });
        refreshResp.IsSuccessStatusCode.Should().BeTrue();
        var refJson = await refreshResp.Content.ReadFromJsonAsync<dynamic>();
        string? newToken = refJson?.token;
        newToken.Should().NotBeNull().And.NotBe(token);
        // 3. Logout (revoke)
        var revokeResp = await client.PostAsJsonAsync("/api/auth/logout", new { Token = newToken });
        revokeResp.IsSuccessStatusCode.Should().BeTrue();
        // 4. Reuse revoked token should fail protected endpoint
        var protectedReq = new HttpRequestMessage(HttpMethod.Get, "/api/users/me");
        protectedReq.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", newToken);
        var protectedResp = await client.SendAsync(protectedReq);
        protectedResp.StatusCode.Should().Be(System.Net.HttpStatusCode.Unauthorized);
    }
}
