using System.Net;
using System.Net.Http.Json;
using LensFlow.Api.Contracts.Auth;
using LensFlow.Application.Common.Authorization;
using LensFlow.IntegrationTests.Infrastructure;

namespace LensFlow.IntegrationTests;

public sealed class AuthTests
    : IClassFixture<LensFlowWebApplicationFactory>
{
    private readonly LensFlowWebApplicationFactory _factory;

    public AuthTests(LensFlowWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsUserAndCookie()
    {
        using var client = _factory.CreateAnonymousClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest(
                LensFlowWebApplicationFactory.AdministratorEmail,
                LensFlowWebApplicationFactory.TestPassword));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(
            response.Headers.GetValues("Set-Cookie"),
            value =>
                value.Contains("LensFlow.Auth=", StringComparison.Ordinal) &&
                value.Contains("httponly", StringComparison.OrdinalIgnoreCase));

        var user = await response.Content
            .ReadFromJsonAsync<AuthUserResponse>();

        Assert.NotNull(user);
        Assert.Equal(
            LensFlowWebApplicationFactory.AdministratorEmail,
            user.Email);
        Assert.Contains("Administrator", user.Roles);
        Assert.Contains(Permissions.Users.View, user.Permissions);
    }

    [Fact]
    public async Task Login_WithInvalidPassword_ReturnsUnauthorized()
    {
        using var client = _factory.CreateAnonymousClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest(
                LensFlowWebApplicationFactory.AdministratorEmail,
                "Incorrect123!"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(
            "INVALID_CREDENTIALS",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Me_WithAuthenticatedCookie_ReturnsCurrentUser()
    {
        using var client =
            await _factory.CreateAdministratorClientAsync();

        var response = await client.GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Content
            .ReadFromJsonAsync<AuthUserResponse>();
        Assert.NotNull(user);
        Assert.Equal(
            LensFlowWebApplicationFactory.AdministratorEmail,
            user.Email);
        Assert.Contains(Permissions.Audit.View, user.Permissions);
    }

    [Fact]
    public async Task Logout_InvalidatesAuthenticationCookie()
    {
        using var client =
            await _factory.CreateAdministratorClientAsync();

        var logoutResponse =
            await client.PostAsync("/api/v1/auth/logout", null);
        var meResponse = await client.GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, meResponse.StatusCode);
    }

    [Fact]
    public async Task Me_WithoutAuthentication_ReturnsUnauthorized()
    {
        using var client = _factory.CreateAnonymousClient();

        var response = await client.GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
