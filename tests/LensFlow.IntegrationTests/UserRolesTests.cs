using System.Net;
using System.Net.Http.Json;
using LensFlow.Api.Contracts.Roles;
using LensFlow.Api.Contracts.Users;
using LensFlow.Application.Common.Authorization;
using LensFlow.Infrastructure.Identity;
using LensFlow.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace LensFlow.IntegrationTests;

public sealed class UserRolesTests
    : IClassFixture<LensFlowWebApplicationFactory>
{
    private readonly LensFlowWebApplicationFactory _factory;

    public UserRolesTests(LensFlowWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task UpdateRoles_AssignsRoleToUser()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Users.Manage,
                Permissions.Roles.Manage);
        var user = await CreateUserAsync(client);
        var role = await CreateRoleAsync(client);

        var response = await client.PutAsJsonAsync(
            $"/api/v1/users/{user.Id}/roles",
            new UpdateUserRolesRequest(new[] { role.Id }));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content
            .ReadFromJsonAsync<UserRolesResponse>();
        Assert.NotNull(result);
        Assert.Contains(result.Roles, item => item.Id == role.Id);
    }

    [Fact]
    public async Task UpdateRoles_RemovesExistingRoleFromUser()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Users.Manage,
                Permissions.Roles.Manage);
        var user = await CreateUserAsync(client);
        var role = await CreateRoleAsync(client);
        var assignResponse = await client.PutAsJsonAsync(
            $"/api/v1/users/{user.Id}/roles",
            new UpdateUserRolesRequest(new[] { role.Id }));
        assignResponse.EnsureSuccessStatusCode();

        var response = await client.PutAsJsonAsync(
            $"/api/v1/users/{user.Id}/roles",
            new UpdateUserRolesRequest(Array.Empty<Guid>()));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content
            .ReadFromJsonAsync<UserRolesResponse>();
        Assert.NotNull(result);
        Assert.Empty(result.Roles);
    }

    [Fact]
    public async Task UpdateRoles_CannotRemoveLastAdministrator()
    {
        using var client =
            await _factory.CreateAdministratorClientAsync();
        var administratorId = await _factory.ExecuteScopeAsync(
            async services =>
            {
                var userManager = services
                    .GetRequiredService<UserManager<ApplicationUser>>();
                return (await userManager.FindByEmailAsync(
                    LensFlowWebApplicationFactory.AdministratorEmail))!.Id;
            });

        var response = await client.PutAsJsonAsync(
            $"/api/v1/users/{administratorId}/roles",
            new UpdateUserRolesRequest(Array.Empty<Guid>()));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(
            "LAST_ADMINISTRATOR",
            await response.ReadErrorCodeAsync());
    }

    private static async Task<UserListItemResponse> CreateUserAsync(
        HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/v1/users",
            new CreateUserRequest(
                $"roles-{Guid.NewGuid():N}@lensflow.test",
                "Role",
                "Target",
                LensFlowWebApplicationFactory.TestPassword));
        response.EnsureSuccessStatusCode();

        return (await response.Content
            .ReadFromJsonAsync<UserListItemResponse>())!;
    }

    private static async Task<RoleListItemResponse> CreateRoleAsync(
        HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/v1/roles",
            new CreateRoleRequest($"Assigned-{Guid.NewGuid():N}"));
        response.EnsureSuccessStatusCode();

        return (await response.Content
            .ReadFromJsonAsync<RoleListItemResponse>())!;
    }
}
