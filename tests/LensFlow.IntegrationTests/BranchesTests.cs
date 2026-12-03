using System.Net;
using System.Net.Http.Json;
using LensFlow.Api.Contracts.Branches;
using LensFlow.Application.Common.Authorization;
using LensFlow.IntegrationTests.Infrastructure;

namespace LensFlow.IntegrationTests;

public sealed class BranchesTests
    : IClassFixture<LensFlowWebApplicationFactory>
{
    private readonly LensFlowWebApplicationFactory _factory;

    public BranchesTests(LensFlowWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetAll_WithBranchesView_ReturnsBranches()
    {
        var branch = await SeedBranchAsync();
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Branches.View);

        var response = await client.GetAsync("/api/v1/branches");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var branches = await response.Content
            .ReadFromJsonAsync<BranchResponse[]>();
        Assert.NotNull(branches);
        Assert.Contains(branches, item => item.Id == branch.Id);
    }

    [Fact]
    public async Task GetById_WithBranchesView_ReturnsBranch()
    {
        var branch = await SeedBranchAsync();
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Branches.View);

        var response = await client.GetAsync(
            $"/api/v1/branches/{branch.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content
            .ReadFromJsonAsync<BranchResponse>();
        Assert.NotNull(result);
        Assert.Equal(branch.Id, result.Id);
    }

    [Fact]
    public async Task Create_WithBranchesManage_CreatesActiveBranch()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Branches.Manage);
        var request = CreateRequest();

        var response = await client.PostAsJsonAsync(
            "/api/v1/branches",
            request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var branch = await response.Content
            .ReadFromJsonAsync<BranchResponse>();
        Assert.NotNull(branch);
        Assert.Equal(request.Code.ToUpperInvariant(), branch.Code);
        Assert.True(branch.IsActive);
    }

    [Fact]
    public async Task Create_WithDuplicateCode_ReturnsConflict()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Branches.Manage);
        var request = CreateRequest();
        var firstResponse = await client.PostAsJsonAsync(
            "/api/v1/branches",
            request);

        var duplicateResponse = await client.PostAsJsonAsync(
            "/api/v1/branches",
            request with { Name = "Another branch" });

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);
        Assert.Equal(
            "BRANCH_CODE_ALREADY_EXISTS",
            await duplicateResponse.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Update_WithBranchesManage_ChangesBranch()
    {
        var branch = await SeedBranchAsync();
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Branches.Manage);
        var request = new UpdateBranchRequest(
            $"E-{Guid.NewGuid():N}"[..12],
            "Edited branch",
            "Edited address",
            "Monterrey",
            "Nuevo Leon");

        var response = await client.PutAsJsonAsync(
            $"/api/v1/branches/{branch.Id}",
            request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content
            .ReadFromJsonAsync<BranchResponse>();
        Assert.NotNull(result);
        Assert.Equal(request.Name, result.Name);
        Assert.Equal(request.City, result.City);
    }

    [Fact]
    public async Task UpdateStatus_CanDeactivateAndReactivateBranch()
    {
        var branch = await SeedBranchAsync();
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Branches.Manage);

        var deactivateResponse = await client.PatchAsJsonAsync(
            $"/api/v1/branches/{branch.Id}/status",
            new UpdateBranchStatusRequest(false));
        var reactivateResponse = await client.PatchAsJsonAsync(
            $"/api/v1/branches/{branch.Id}/status",
            new UpdateBranchStatusRequest(true));

        Assert.Equal(HttpStatusCode.OK, deactivateResponse.StatusCode);
        Assert.False((await deactivateResponse.Content
            .ReadFromJsonAsync<BranchResponse>())!.IsActive);
        Assert.Equal(HttpStatusCode.OK, reactivateResponse.StatusCode);
        Assert.True((await reactivateResponse.Content
            .ReadFromJsonAsync<BranchResponse>())!.IsActive);
    }

    [Fact]
    public async Task GetAll_WithoutBranchesView_ReturnsForbidden()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Branches.Manage);

        var response = await client.GetAsync("/api/v1/branches");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithoutBranchesManage_ReturnsForbidden()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Branches.View);

        var response = await client.PostAsJsonAsync(
            "/api/v1/branches",
            CreateRequest());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task<LensFlow.Domain.Configuration.Branch>
        SeedBranchAsync()
    {
        var branch = TestData.CreateBranch();

        await _factory.ExecuteDbContextAsync(async dbContext =>
        {
            dbContext.Branches.Add(branch);
            await dbContext.SaveChangesAsync();
        });

        return branch;
    }

    private static CreateBranchRequest CreateRequest()
    {
        return new CreateBranchRequest(
            $"C-{Guid.NewGuid():N}"[..12],
            $"Branch {Guid.NewGuid():N}",
            "Test address",
            "Mexico City",
            "CDMX");
    }
}
