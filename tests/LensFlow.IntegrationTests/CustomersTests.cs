using System.Net;
using System.Net.Http.Json;
using LensFlow.Api.Contracts.Customers;
using LensFlow.Application.Common.Authorization;
using LensFlow.Domain.Sales;
using LensFlow.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.IntegrationTests;

public sealed class CustomersTests
    : IClassFixture<LensFlowWebApplicationFactory>
{
    private readonly LensFlowWebApplicationFactory _factory;

    public CustomersTests(
        LensFlowWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetAll_WithCustomersView_ReturnsCustomers()
    {
        var customer = await SeedCustomerAsync();

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Customers.View);

        var response = await client.GetAsync(
            "/api/v1/customers");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var customers = await response.Content
            .ReadFromJsonAsync<CustomerResponse[]>();

        Assert.NotNull(customers);

        Assert.Contains(
            customers,
            item => item.Id == customer.Id);
    }

    [Fact]
    public async Task GetById_WithCustomersView_ReturnsCustomer()
    {
        var customer = await SeedCustomerAsync();

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Customers.View);

        var response = await client.GetAsync(
            $"/api/v1/customers/{customer.Id}");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<CustomerResponse>();

        Assert.NotNull(result);
        Assert.Equal(customer.Id, result.Id);
        Assert.Equal(
            customer.TradeName,
            result.TradeName);
    }

    [Fact]
    public async Task Create_WithCustomersManage_CreatesActiveCustomer()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Customers.Manage);

        var request = CreateRequest();

        var response = await client.PostAsJsonAsync(
            "/api/v1/customers",
            request);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var customer = await response.Content
            .ReadFromJsonAsync<CustomerResponse>();

        Assert.NotNull(customer);

        Assert.Equal(
            request.Code.ToUpperInvariant(),
            customer.Code);

        Assert.Equal(
            request.Email!.ToLowerInvariant(),
            customer.Email);

        Assert.True(customer.IsActive);
    }

    [Fact]
    public async Task Create_WithDuplicateCode_ReturnsConflict()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Customers.Manage);

        var request = CreateRequest();

        var firstResponse =
            await client.PostAsJsonAsync(
                "/api/v1/customers",
                request);

        var duplicateResponse =
            await client.PostAsJsonAsync(
                "/api/v1/customers",
                request with
                {
                    TradeName = "Otra optica"
                });

        Assert.Equal(
            HttpStatusCode.Created,
            firstResponse.StatusCode);

        Assert.Equal(
            HttpStatusCode.Conflict,
            duplicateResponse.StatusCode);

        Assert.Equal(
            "CUSTOMER_CODE_ALREADY_EXISTS",
            await duplicateResponse
                .ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Create_WithInvalidEmail_ReturnsBadRequest()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Customers.Manage);

        var request = CreateRequest() with
        {
            Email = "correo-invalido"
        };

        var response = await client.PostAsJsonAsync(
            "/api/v1/customers",
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            "INVALID_EMAIL",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Update_WithCustomersManage_ChangesCustomer()
    {
        var customer = await SeedCustomerAsync();

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Customers.Manage);

        var request = new UpdateCustomerRequest(
            customer.Code,
            "Optica Editada",
            "Optica Editada S.A. de C.V.",
            "ABC010101ABC",
            "Nuevo Contacto",
            "4777654321",
            "EDITADA@EXAMPLE.COM",
            "Nueva direccion",
            "Leon",
            "Guanajuato",
            "37100");

        var response = await client.PutAsJsonAsync(
            $"/api/v1/customers/{customer.Id}",
            request);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<CustomerResponse>();

        Assert.NotNull(result);

        Assert.Equal(
            "Optica Editada",
            result.TradeName);

        Assert.Equal(
            "editada@example.com",
            result.Email);

        Assert.Equal(
            "ABC010101ABC",
            result.TaxId);
    }

    [Fact]
    public async Task UpdateStatus_CanDeactivateAndReactivateCustomer()
    {
        var customer = await SeedCustomerAsync();

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Customers.Manage);

        var deactivateResponse =
            await client.PatchAsJsonAsync(
                $"/api/v1/customers/{customer.Id}/status",
                new UpdateCustomerStatusRequest(false));

        Assert.Equal(
            HttpStatusCode.OK,
            deactivateResponse.StatusCode);

        var deactivated =
            await deactivateResponse.Content
                .ReadFromJsonAsync<CustomerResponse>();

        Assert.NotNull(deactivated);
        Assert.False(deactivated.IsActive);

        var reactivateResponse =
            await client.PatchAsJsonAsync(
                $"/api/v1/customers/{customer.Id}/status",
                new UpdateCustomerStatusRequest(true));

        Assert.Equal(
            HttpStatusCode.OK,
            reactivateResponse.StatusCode);

        var reactivated =
            await reactivateResponse.Content
                .ReadFromJsonAsync<CustomerResponse>();

        Assert.NotNull(reactivated);
        Assert.True(reactivated.IsActive);
    }

    [Fact]
    public async Task GetAll_WithoutCustomersView_ReturnsForbidden()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Customers.Manage);

        var response = await client.GetAsync(
            "/api/v1/customers");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task Create_WithoutCustomersManage_ReturnsForbidden()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Customers.View);

        var response = await client.PostAsJsonAsync(
            "/api/v1/customers",
            CreateRequest());

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task Update_CreatesAuditLogForOpticalCustomer()
    {
        var customer = await SeedCustomerAsync();

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Customers.Manage);

        var request = new UpdateCustomerRequest(
            customer.Code,
            "Optica Auditada",
            customer.LegalName,
            customer.TaxId,
            customer.ContactName,
            customer.Phone,
            customer.Email,
            customer.Address,
            customer.City,
            customer.State,
            customer.PostalCode);

        var response = await client.PutAsJsonAsync(
            $"/api/v1/customers/{customer.Id}",
            request);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var audit = await _factory
            .ExecuteDbContextAsync(
                dbContext =>
                    dbContext.AuditLogs
                        .AsNoTracking()
                        .SingleAsync(log =>
                            log.EntityName ==
                                nameof(OpticalCustomer) &&
                            log.EntityId ==
                                customer.Id.ToString() &&
                            log.Action ==
                                "MODIFIED"));

        Assert.Equal(
            "PUT",
            audit.HttpMethod);

        Assert.Equal(
            $"/api/v1/customers/{customer.Id}",
            audit.RequestPath);

        Assert.NotNull(audit.UserId);

        Assert.False(
            string.IsNullOrWhiteSpace(
                audit.CorrelationId));
    }

    private async Task<OpticalCustomer>
        SeedCustomerAsync()
    {
        var customer =
            TestData.CreateOpticalCustomer();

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

    private static CreateCustomerRequest
        CreateRequest()
    {
        var suffix =
            Guid.NewGuid().ToString("N");

        return new CreateCustomerRequest(
            $"C-{suffix}"[..12],
            $"Optica {suffix}",
            "Optica Demo S.A. de C.V.",
            "XAXX010101000",
            "Contacto Demo",
            "4771234567",
            $"optica-{suffix}@lensflow.test",
            "Blvd. Prueba 123",
            "Leon",
            "Guanajuato",
            "37000");
    }
}