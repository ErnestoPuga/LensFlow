using System.Net;
using System.Net.Http.Json;
using LensFlow.Api.Contracts.Warehouses;
using LensFlow.Application.Common.Authorization;
using LensFlow.Domain.Configuration;
using LensFlow.IntegrationTests.Infrastructure;

namespace LensFlow.IntegrationTests;

public sealed class WarehousesTests
    : IClassFixture<LensFlowWebApplicationFactory>
{
    private readonly LensFlowWebApplicationFactory _factory;

    public WarehousesTests(LensFlowWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetAll_WithWarehousesView_ReturnsWarehouses()
    {
        var (_, warehouse) = await SeedWarehouseAsync();
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Warehouses.View);

        var response = await client.GetAsync("/api/v1/warehouses");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var warehouses = await response.Content
            .ReadFromJsonAsync<WarehouseResponse[]>();
        Assert.NotNull(warehouses);
        Assert.Contains(warehouses, item => item.Id == warehouse.Id);
    }

    [Fact]
    public async Task Create_WithValidBranch_CreatesWarehouse()
    {
        var branch = await SeedBranchAsync();
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Warehouses.Manage);
        var request = CreateRequest(branch.Id);

        var response = await client.PostAsJsonAsync(
            "/api/v1/warehouses",
            request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var warehouse = await response.Content
            .ReadFromJsonAsync<WarehouseResponse>();
        Assert.NotNull(warehouse);
        Assert.Equal(branch.Id, warehouse.BranchId);
        Assert.Equal(request.Code.ToUpperInvariant(), warehouse.Code);
    }

    [Fact]
    public async Task Create_WithUnknownBranch_ReturnsInvalidBranch()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Warehouses.Manage);

        var response = await client.PostAsJsonAsync(
            "/api/v1/warehouses",
            CreateRequest(Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "INVALID_BRANCH",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Create_WithInactiveBranch_ReturnsConflict()
    {
        var branch = await SeedBranchAsync(isActive: false);
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Warehouses.Manage);

        var response = await client.PostAsJsonAsync(
            "/api/v1/warehouses",
            CreateRequest(branch.Id));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(
            "BRANCH_INACTIVE",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Create_WithDuplicateCodeInSameBranch_ReturnsConflict()
    {
        var branch = await SeedBranchAsync();
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Warehouses.Manage);
        var request = CreateRequest(branch.Id);
        var firstResponse = await client.PostAsJsonAsync(
            "/api/v1/warehouses",
            request);

        var duplicateResponse = await client.PostAsJsonAsync(
            "/api/v1/warehouses",
            request with { Name = "Second warehouse" });

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);
        Assert.Equal(
            "WAREHOUSE_CODE_ALREADY_EXISTS",
            await duplicateResponse.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Create_AllowsSameCodeInDifferentBranches()
    {
        var firstBranch = await SeedBranchAsync();
        var secondBranch = await SeedBranchAsync();
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Warehouses.Manage);
        var code = $"W-{Guid.NewGuid():N}"[..12];

        var firstResponse = await client.PostAsJsonAsync(
            "/api/v1/warehouses",
            CreateRequest(firstBranch.Id) with { Code = code });
        var secondResponse = await client.PostAsJsonAsync(
            "/api/v1/warehouses",
            CreateRequest(secondBranch.Id) with { Code = code });

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Created, secondResponse.StatusCode);
    }

    [Fact]
    public async Task Update_WithWarehousesManage_ChangesWarehouse()
    {
        var (_, warehouse) = await SeedWarehouseAsync();
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Warehouses.Manage);
        var request = new UpdateWarehouseRequest(
            $"U-{Guid.NewGuid():N}"[..12],
            "Updated warehouse",
            "Updated description");

        var response = await client.PutAsJsonAsync(
            $"/api/v1/warehouses/{warehouse.Id}",
            request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content
            .ReadFromJsonAsync<WarehouseResponse>();
        Assert.NotNull(result);
        Assert.Equal(request.Name, result.Name);
        Assert.Equal(request.Description, result.Description);
    }

    [Fact]
    public async Task UpdateStatus_CanDeactivateAndReactivateWarehouse()
    {
        var (_, warehouse) = await SeedWarehouseAsync();
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Warehouses.Manage);

        var deactivateResponse = await client.PatchAsJsonAsync(
            $"/api/v1/warehouses/{warehouse.Id}/status",
            new UpdateWarehouseStatusRequest(false));
        var reactivateResponse = await client.PatchAsJsonAsync(
            $"/api/v1/warehouses/{warehouse.Id}/status",
            new UpdateWarehouseStatusRequest(true));

        Assert.Equal(HttpStatusCode.OK, deactivateResponse.StatusCode);
        Assert.False((await deactivateResponse.Content
            .ReadFromJsonAsync<WarehouseResponse>())!.IsActive);
        Assert.Equal(HttpStatusCode.OK, reactivateResponse.StatusCode);
        Assert.True((await reactivateResponse.Content
            .ReadFromJsonAsync<WarehouseResponse>())!.IsActive);
    }

    [Fact]
    public async Task GetAll_WithoutWarehousesView_ReturnsForbidden()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Warehouses.Manage);

        var response = await client.GetAsync("/api/v1/warehouses");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithoutWarehousesManage_ReturnsForbidden()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Warehouses.View);

        var response = await client.PostAsJsonAsync(
            "/api/v1/warehouses",
            CreateRequest(Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task<Branch> SeedBranchAsync(
        bool isActive = true)
    {
        var branch = TestData.CreateBranch(isActive);

        await _factory.ExecuteDbContextAsync(async dbContext =>
        {
            dbContext.Branches.Add(branch);
            await dbContext.SaveChangesAsync();
        });

        return branch;
    }

    private async Task<(Branch Branch, Warehouse Warehouse)>
        SeedWarehouseAsync()
    {
        var branch = TestData.CreateBranch();
        var warehouse = TestData.CreateWarehouse(branch.Id);

        await _factory.ExecuteDbContextAsync(async dbContext =>
        {
            dbContext.Branches.Add(branch);
            dbContext.Warehouses.Add(warehouse);
            await dbContext.SaveChangesAsync();
        });

        return (branch, warehouse);
    }

    private static CreateWarehouseRequest CreateRequest(
        Guid branchId)
    {
        return new CreateWarehouseRequest(
            branchId,
            $"W-{Guid.NewGuid():N}"[..12],
            $"Warehouse {Guid.NewGuid():N}",
            "Test warehouse");
    }
}
