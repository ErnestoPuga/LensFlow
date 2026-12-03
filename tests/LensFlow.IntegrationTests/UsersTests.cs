using System.Net;
using System.Net.Http.Json;
using LensFlow.Api.Contracts.Users;
using LensFlow.Application.Common.Authorization;
using LensFlow.Infrastructure.Identity;
using LensFlow.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace LensFlow.IntegrationTests;

public sealed class UsersTests
    : IClassFixture<LensFlowWebApplicationFactory>
{
    private readonly LensFlowWebApplicationFactory _factory;

    public UsersTests(LensFlowWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetAll_WithUsersView_ReturnsUsers()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Users.View);

        var response = await client.GetAsync("/api/v1/users");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var users = await response.Content
            .ReadFromJsonAsync<UserListItemResponse[]>();
        Assert.NotNull(users);
        Assert.NotEmpty(users);
    }

    [Fact]
    public async Task GetAll_WithoutUsersView_ReturnsForbidden()
    {
        using var client =
            await _factory.CreateClientWithPermissionsAsync();

        var response = await client.GetAsync("/api/v1/users");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithUsersManage_PersistsUser()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Users.Manage);
        var request = CreateRequest();

        var response = await client.PostAsJsonAsync(
            "/api/v1/users",
            request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var user = await response.Content
            .ReadFromJsonAsync<UserListItemResponse>();
        Assert.NotNull(user);
        Assert.Equal(request.Email, user.Email);
        Assert.True(user.IsActive);

        var exists = await _factory.ExecuteScopeAsync(async services =>
        {
            var userManager = services
                .GetRequiredService<UserManager<ApplicationUser>>();
            return await userManager.FindByEmailAsync(request.Email) is not null;
        });
        Assert.True(exists);
    }

    [Fact]
    public async Task Create_WithDuplicateEmail_ReturnsConflict()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Users.Manage);
        var request = CreateRequest();
        var firstResponse = await client.PostAsJsonAsync(
            "/api/v1/users",
            request);

        var duplicateResponse = await client.PostAsJsonAsync(
            "/api/v1/users",
            request);

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);
        Assert.Equal(
            "EMAIL_ALREADY_EXISTS",
            await duplicateResponse.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Update_WithUsersManage_ChangesUserFields()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Users.Manage);
        var created = await CreateUserAsync(client);
        var request = new UpdateUserRequest(
            $"updated-{Guid.NewGuid():N}@lensflow.test",
            "Updated",
            "Person");

        var response = await client.PutAsJsonAsync(
            $"/api/v1/users/{created.Id}",
            request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Content
            .ReadFromJsonAsync<UserDetailsResponse>();
        Assert.NotNull(user);
        Assert.Equal(request.Email, user.Email);
        Assert.Equal(request.FirstName, user.FirstName);
        Assert.Equal(request.LastName, user.LastName);
    }

    [Fact]
    public async Task UpdateStatus_CanDeactivateAndReactivateUser()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Users.Manage);
        var created = await CreateUserAsync(client);

        var deactivateResponse = await client.PatchAsJsonAsync(
            $"/api/v1/users/{created.Id}/status",
            new UpdateUserStatusRequest(false));
        var reactivateResponse = await client.PatchAsJsonAsync(
            $"/api/v1/users/{created.Id}/status",
            new UpdateUserStatusRequest(true));

        Assert.Equal(HttpStatusCode.OK, deactivateResponse.StatusCode);
        Assert.False((await deactivateResponse.Content
            .ReadFromJsonAsync<UserDetailsResponse>())!.IsActive);
        Assert.Equal(HttpStatusCode.OK, reactivateResponse.StatusCode);
        Assert.True((await reactivateResponse.Content
            .ReadFromJsonAsync<UserDetailsResponse>())!.IsActive);
    }

    private async Task<UserListItemResponse> CreateUserAsync(
        HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/v1/users",
            CreateRequest());
        response.EnsureSuccessStatusCode();

        return (await response.Content
            .ReadFromJsonAsync<UserListItemResponse>())!;
    }

    private static CreateUserRequest CreateRequest()
    {
        return new CreateUserRequest(
            $"created-{Guid.NewGuid():N}@lensflow.test",
            "Created",
            "User",
            LensFlowWebApplicationFactory.TestPassword);
    }
}
