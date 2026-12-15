using System.Net;
using System.Net.Http.Json;
using LensFlow.Api.Contracts.CommercialConditions;
using LensFlow.Application.Common.Authorization;
using LensFlow.Domain.Sales;
using LensFlow.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.IntegrationTests;

public sealed class CommercialConditionsTests
    : IClassFixture<LensFlowWebApplicationFactory>
{
    private readonly LensFlowWebApplicationFactory _factory;

    public CommercialConditionsTests(
        LensFlowWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetAll_WithViewPermission_ReturnsConditions()
    {
        var customer = await SeedCustomerAsync();

        var condition =
            await SeedConditionAsync(customer.Id);

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.CommercialConditions.View);

        var response = await client.GetAsync(
            "/api/v1/commercial-conditions");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var conditions = await response.Content
            .ReadFromJsonAsync<
                CommercialConditionResponse[]>();

        Assert.NotNull(conditions);

        Assert.Contains(
            conditions,
            item => item.Id == condition.Id);
    }

    [Fact]
    public async Task GetById_WithViewPermission_ReturnsCondition()
    {
        var customer = await SeedCustomerAsync();

        var condition =
            await SeedConditionAsync(customer.Id);

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.CommercialConditions.View);

        var response = await client.GetAsync(
            $"/api/v1/commercial-conditions/{condition.Id}");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<
                CommercialConditionResponse>();

        Assert.NotNull(result);

        Assert.Equal(
            condition.Id,
            result.Id);

        Assert.Equal(
            customer.Id,
            result.OpticalCustomerId);

        Assert.Equal(
            customer.TradeName,
            result.OpticalCustomerTradeName);
    }

    [Fact]
    public async Task GetByCustomer_ReturnsCustomerCondition()
    {
        var customer = await SeedCustomerAsync();

        var condition =
            await SeedConditionAsync(customer.Id);

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.CommercialConditions.View);

        var response = await client.GetAsync(
            $"/api/v1/commercial-conditions/by-customer/{customer.Id}");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<
                CommercialConditionResponse>();

        Assert.NotNull(result);

        Assert.Equal(
            condition.Id,
            result.Id);

        Assert.Equal(
            customer.Id,
            result.OpticalCustomerId);
    }

    [Fact]
    public async Task Create_WithManagePermission_CreatesCondition()
    {
        var customer = await SeedCustomerAsync();

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.CommercialConditions.Manage);

        var request =
            CreateRequest(customer.Id);

        var response = await client.PostAsJsonAsync(
            "/api/v1/commercial-conditions",
            request);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<
                CommercialConditionResponse>();

        Assert.NotNull(result);

        Assert.Equal(
            customer.Id,
            result.OpticalCustomerId);

        Assert.Equal(
            10m,
            result.DiscountPercent);

        Assert.True(result.CreditEnabled);
        Assert.Equal(30, result.CreditDays);
        Assert.Equal(50000m, result.CreditLimit);
        Assert.True(result.IsActive);
    }

    [Fact]
    public async Task Create_ForInactiveCustomer_ReturnsBadRequest()
    {
        var customer =
            await SeedCustomerAsync(
                isActive: false);

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.CommercialConditions.Manage);

        var response = await client.PostAsJsonAsync(
            "/api/v1/commercial-conditions",
            CreateRequest(customer.Id));

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            "CUSTOMER_INACTIVE",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Create_WhenConditionAlreadyExists_ReturnsConflict()
    {
        var customer = await SeedCustomerAsync();

        await SeedConditionAsync(customer.Id);

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.CommercialConditions.Manage);

        var response = await client.PostAsJsonAsync(
            "/api/v1/commercial-conditions",
            CreateRequest(customer.Id));

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);

        Assert.Equal(
            "COMMERCIAL_CONDITION_ALREADY_EXISTS",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Create_WithInvalidDiscount_ReturnsBadRequest()
    {
        var customer = await SeedCustomerAsync();

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.CommercialConditions.Manage);

        var request =
            CreateRequest(customer.Id) with
            {
                DiscountPercent = 110m
            };

        var response = await client.PostAsJsonAsync(
            "/api/v1/commercial-conditions",
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            "INVALID_DISCOUNT_PERCENT",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Create_WithInvalidCreditDays_ReturnsBadRequest()
    {
        var customer = await SeedCustomerAsync();

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.CommercialConditions.Manage);

        var request =
            CreateRequest(customer.Id) with
            {
                CreditEnabled = true,
                CreditDays = 0
            };

        var response = await client.PostAsJsonAsync(
            "/api/v1/commercial-conditions",
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            "INVALID_CREDIT_DAYS",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Create_WithInvalidCreditLimit_ReturnsBadRequest()
    {
        var customer = await SeedCustomerAsync();

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.CommercialConditions.Manage);

        var request =
            CreateRequest(customer.Id) with
            {
                CreditEnabled = true,
                CreditLimit = 0m
            };

        var response = await client.PostAsJsonAsync(
            "/api/v1/commercial-conditions",
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            "INVALID_CREDIT_LIMIT",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Create_WithCreditDisabled_NormalizesCreditValuesToZero()
    {
        var customer = await SeedCustomerAsync();

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.CommercialConditions.Manage);

        var request =
            CreateRequest(customer.Id) with
            {
                CreditEnabled = false,
                CreditDays = 90,
                CreditLimit = 250000m
            };

        var response = await client.PostAsJsonAsync(
            "/api/v1/commercial-conditions",
            request);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<
                CommercialConditionResponse>();

        Assert.NotNull(result);

        Assert.False(result.CreditEnabled);
        Assert.Equal(0, result.CreditDays);
        Assert.Equal(0m, result.CreditLimit);
    }

    [Fact]
    public async Task Update_WithManagePermission_ChangesCondition()
    {
        var customer = await SeedCustomerAsync();

        var condition =
            await SeedConditionAsync(customer.Id);

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.CommercialConditions.Manage);

        var request =
            new UpdateCommercialConditionRequest(
                15m,
                true,
                45,
                75000m,
                "Condiciones actualizadas");

        var response = await client.PutAsJsonAsync(
            $"/api/v1/commercial-conditions/{condition.Id}",
            request);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<
                CommercialConditionResponse>();

        Assert.NotNull(result);

        Assert.Equal(
            15m,
            result.DiscountPercent);

        Assert.True(
            result.CreditEnabled);

        Assert.Equal(
            45,
            result.CreditDays);

        Assert.Equal(
            75000m,
            result.CreditLimit);

        Assert.Equal(
            "Condiciones actualizadas",
            result.Notes);
    }

    [Fact]
    public async Task UpdateStatus_CanDeactivateAndReactivateCondition()
    {
        var customer = await SeedCustomerAsync();

        var condition =
            await SeedConditionAsync(customer.Id);

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.CommercialConditions.Manage);

        var deactivateResponse =
            await client.PatchAsJsonAsync(
                $"/api/v1/commercial-conditions/{condition.Id}/status",
                new UpdateCommercialConditionStatusRequest(
                    false));

        Assert.Equal(
            HttpStatusCode.OK,
            deactivateResponse.StatusCode);

        var deactivated =
            await deactivateResponse.Content
                .ReadFromJsonAsync<
                    CommercialConditionResponse>();

        Assert.NotNull(deactivated);
        Assert.False(deactivated.IsActive);

        var reactivateResponse =
            await client.PatchAsJsonAsync(
                $"/api/v1/commercial-conditions/{condition.Id}/status",
                new UpdateCommercialConditionStatusRequest(
                    true));

        Assert.Equal(
            HttpStatusCode.OK,
            reactivateResponse.StatusCode);

        var reactivated =
            await reactivateResponse.Content
                .ReadFromJsonAsync<
                    CommercialConditionResponse>();

        Assert.NotNull(reactivated);
        Assert.True(reactivated.IsActive);
    }

    [Fact]
    public async Task Permissions_AreEnforced()
    {
        var customer = await SeedCustomerAsync();

        using var viewClient = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.CommercialConditions.View);

        var createResponse =
            await viewClient.PostAsJsonAsync(
                "/api/v1/commercial-conditions",
                CreateRequest(customer.Id));

        Assert.Equal(
            HttpStatusCode.Forbidden,
            createResponse.StatusCode);

        using var manageClient = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.CommercialConditions.Manage);

        var getResponse =
            await manageClient.GetAsync(
                "/api/v1/commercial-conditions");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            getResponse.StatusCode);
    }

    [Fact]
    public async Task Update_CreatesAuditLog()
    {
        var customer = await SeedCustomerAsync();

        var condition =
            await SeedConditionAsync(customer.Id);

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.CommercialConditions.Manage);

        var request =
            new UpdateCommercialConditionRequest(
                20m,
                true,
                60,
                100000m,
                "Actualización auditada");

        var response = await client.PutAsJsonAsync(
            $"/api/v1/commercial-conditions/{condition.Id}",
            request);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var audit =
            await _factory.ExecuteDbContextAsync(
                dbContext =>
                    dbContext.AuditLogs
                        .AsNoTracking()
                        .SingleAsync(log =>
                            log.EntityName ==
                                nameof(
                                    CommercialCondition) &&
                            log.EntityId ==
                                condition.Id.ToString() &&
                            log.Action ==
                                "MODIFIED"));

        Assert.Equal(
            "PUT",
            audit.HttpMethod);

        Assert.Equal(
            $"/api/v1/commercial-conditions/{condition.Id}",
            audit.RequestPath);

        Assert.NotNull(
            audit.UserId);

        Assert.False(
            string.IsNullOrWhiteSpace(
                audit.CorrelationId));
    }

    private async Task<OpticalCustomer>
        SeedCustomerAsync(
            bool isActive = true)
    {
        var customer =
            TestData.CreateOpticalCustomer(
                isActive);

        await _factory.ExecuteDbContextAsync(
            async dbContext =>
            {
                dbContext.OpticalCustomers
                    .Add(customer);

                await dbContext
                    .SaveChangesAsync();
            });

        return customer;
    }

    private async Task<CommercialCondition>
        SeedConditionAsync(
            Guid customerId)
    {
        var condition =
            TestData.CreateCommercialCondition(
                customerId);

        await _factory.ExecuteDbContextAsync(
            async dbContext =>
            {
                dbContext.CommercialConditions
                    .Add(condition);

                await dbContext
                    .SaveChangesAsync();
            });

        return condition;
    }

    private static CreateCommercialConditionRequest
        CreateRequest(
            Guid customerId)
    {
        return new CreateCommercialConditionRequest(
            customerId,
            10m,
            true,
            30,
            50000m,
            "Condiciones comerciales iniciales");
    }
}