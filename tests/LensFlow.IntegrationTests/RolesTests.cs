using System.Net;
using System.Net.Http.Json;
using LensFlow.Api.Contracts.Roles;
using LensFlow.Application.Common.Authorization;
using LensFlow.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace LensFlow.IntegrationTests;

public sealed class RolesTests
    : IClassFixture<LensFlowWebApplicationFactory>
{
    private readonly LensFlowWebApplicationFactory _factory;

    public RolesTests(LensFlowWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetAll_WithRolesView_ReturnsRoles()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Roles.View);

        var response = await client.GetAsync("/api/v1/roles");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var roles = await response.Content
            .ReadFromJsonAsync<RoleListItemResponse[]>();
        Assert.NotNull(roles);
        Assert.Contains(roles, role => role.Name == "Administrator");
    }

    [Fact]
    public async Task Create_WithRolesManage_CreatesRole()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Roles.Manage);
        var roleName = $"Role-{Guid.NewGuid():N}";

        var response = await client.PostAsJsonAsync(
            "/api/v1/roles",
            new CreateRoleRequest(roleName));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var role = await response.Content
            .ReadFromJsonAsync<RoleListItemResponse>();
        Assert.NotNull(role);
        Assert.Equal(roleName, role.Name);
    }

    [Fact]
    public async Task Create_WithDuplicateName_ReturnsConflict()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Roles.Manage);
        var request = new CreateRoleRequest(
            $"Role-{Guid.NewGuid():N}");
        var firstResponse = await client.PostAsJsonAsync(
            "/api/v1/roles",
            request);

        var duplicateResponse = await client.PostAsJsonAsync(
            "/api/v1/roles",
            request);

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);
        Assert.Equal(
            "ROLE_ALREADY_EXISTS",
            await duplicateResponse.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task UpdatePermissions_AssignsRequestedRoleClaims()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Roles.Manage);
        var role = await CreateRoleAsync(client);
        var requestedPermissions = new[]
        {
            Permissions.Branches.View,
            Permissions.Warehouses.Manage
        };

        var response = await client.PutAsJsonAsync(
            $"/api/v1/roles/{role.Id}/permissions",
            new UpdateRolePermissionsRequest(requestedPermissions));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content
            .ReadFromJsonAsync<RolePermissionsResponse>();
        Assert.NotNull(result);
        Assert.Equal(
            requestedPermissions.OrderBy(value => value),
            result.Permissions);
    }

    [Fact]
    public async Task UpdatePermissions_ForAdministrator_ReturnsConflict()
    {
        using var client =
            await _factory.CreateAdministratorClientAsync();
        var administratorId = await _factory.ExecuteScopeAsync(
            async services =>
            {
                var roleManager = services.GetRequiredService<
                    RoleManager<IdentityRole<Guid>>>();
                return (await roleManager.FindByNameAsync("Administrator"))!.Id;
            });

        var response = await client.PutAsJsonAsync(
            $"/api/v1/roles/{administratorId}/permissions",
            new UpdateRolePermissionsRequest(
                new[] { Permissions.Users.View }));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(
            "SYSTEM_ROLE_PROTECTED",
            await response.ReadErrorCodeAsync());
    }

    private static async Task<RoleListItemResponse> CreateRoleAsync(
        HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/v1/roles",
            new CreateRoleRequest($"Role-{Guid.NewGuid():N}"));
        response.EnsureSuccessStatusCode();

        return (await response.Content
            .ReadFromJsonAsync<RoleListItemResponse>())!;
    }
}
