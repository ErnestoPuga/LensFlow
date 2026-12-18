using System.Net;
using System.Net.Http.Json;
using LensFlow.Api.Contracts.Quotations;
using LensFlow.Application.Common.Authorization;
using LensFlow.Domain.Sales;
using LensFlow.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.IntegrationTests;

public sealed class QuotationsTests
    : IClassFixture<LensFlowWebApplicationFactory>
{
    private readonly LensFlowWebApplicationFactory _factory;

    public QuotationsTests(
        LensFlowWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetAll_WithViewPermission_ReturnsQuotations()
    {
        var customer = await SeedCustomerAsync();

        using var manageClient =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.Manage);

        var created = await CreateQuotationAsync(
            manageClient,
            customer.Id);

        using var viewClient =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.View);

        var response = await viewClient.GetAsync(
            "/api/v1/quotations");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var quotations =
            await response.Content
                .ReadFromJsonAsync<QuotationResponse[]>();

        Assert.NotNull(quotations);

        Assert.Contains(
            quotations,
            quotation =>
                quotation.Id == created.Id);
    }

    [Fact]
    public async Task GetById_WithViewPermission_ReturnsQuotation()
    {
        var customer = await SeedCustomerAsync();

        using var manageClient =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.Manage);

        var created = await CreateQuotationAsync(
            manageClient,
            customer.Id);

        using var viewClient =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.View);

        var response = await viewClient.GetAsync(
            $"/api/v1/quotations/{created.Id}");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result =
            await response.Content
                .ReadFromJsonAsync<QuotationResponse>();

        Assert.NotNull(result);

        Assert.Equal(
            created.Id,
            result.Id);

        Assert.Equal(
            customer.Id,
            result.OpticalCustomerId);

        Assert.Single(result.Items);
    }

    [Fact]
    public async Task Create_CalculatesTotalsAndSnapshotsCommercialConditions()
    {
        var customer = await SeedCustomerAsync();

        await SeedConditionAsync(
            customer.Id,
            discountPercent: 10m,
            creditEnabled: true,
            creditDays: 30,
            creditLimit: 50000m);

        using var client =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.Manage);

        var request =
            CreateRequest(
                customer.Id,
                quantity: 2m,
                unitPrice: 1000m,
                taxRate: 16m);

        var response = await client.PostAsJsonAsync(
            "/api/v1/quotations",
            request);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var result =
            await response.Content
                .ReadFromJsonAsync<QuotationResponse>();

        Assert.NotNull(result);

        Assert.Equal(
            10m,
            result.DiscountPercentApplied);

        Assert.True(
            result.CreditEnabledApplied);

        Assert.Equal(
            30,
            result.CreditDaysApplied);

        Assert.Equal(
            50000m,
            result.CreditLimitApplied);

        Assert.Equal(
            2000m,
            result.Subtotal);

        Assert.Equal(
            200m,
            result.DiscountAmount);

        Assert.Equal(
            288m,
            result.TaxAmount);

        Assert.Equal(
            2088m,
            result.Total);

        var item = Assert.Single(
            result.Items);

        Assert.Equal(
            2000m,
            item.Subtotal);

        Assert.Equal(
            288m,
            item.TaxAmount);

        Assert.Equal(
            2088m,
            item.Total);

        Assert.Equal(
            "Draft",
            result.Status);
    }

    [Fact]
    public async Task Create_WithoutCommercialConditions_UsesZeroDefaults()
    {
        var customer = await SeedCustomerAsync();

        using var client =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.Manage);

        var response = await client.PostAsJsonAsync(
            "/api/v1/quotations",
            CreateRequest(customer.Id));

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var result =
            await response.Content
                .ReadFromJsonAsync<QuotationResponse>();

        Assert.NotNull(result);

        Assert.Equal(
            0m,
            result.DiscountPercentApplied);

        Assert.False(
            result.CreditEnabledApplied);

        Assert.Equal(
            0,
            result.CreditDaysApplied);

        Assert.Equal(
            0m,
            result.CreditLimitApplied);
    }

    [Fact]
    public async Task Create_WithPatientFromAnotherCustomer_ReturnsBadRequest()
    {
        var firstCustomer =
            await SeedCustomerAsync();

        var secondCustomer =
            await SeedCustomerAsync();

        var patient =
            await SeedPatientAsync(
                secondCustomer.Id);

        using var client =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.Manage);

        var response = await client.PostAsJsonAsync(
            "/api/v1/quotations",
            CreateRequest(
                firstCustomer.Id,
                patient.Id));

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            "PATIENT_CUSTOMER_MISMATCH",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Create_WithInactiveCustomer_ReturnsBadRequest()
    {
        var customer =
            await SeedCustomerAsync(
                isActive: false);

        using var client =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.Manage);

        var response = await client.PostAsJsonAsync(
            "/api/v1/quotations",
            CreateRequest(customer.Id));

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            "CUSTOMER_INACTIVE",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Create_WithInactivePatient_ReturnsBadRequest()
    {
        var customer =
            await SeedCustomerAsync();

        var patient =
            await SeedPatientAsync(
                customer.Id,
                isActive: false);

        using var client =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.Manage);

        var response = await client.PostAsJsonAsync(
            "/api/v1/quotations",
            CreateRequest(
                customer.Id,
                patient.Id));

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            "PATIENT_INACTIVE",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Create_WithoutItems_ReturnsBadRequest()
    {
        var customer =
            await SeedCustomerAsync();

        using var client =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.Manage);

        var request =
            CreateRequest(customer.Id) with
            {
                Items =
                    Array.Empty<
                        QuotationItemRequest>()
            };

        var response = await client.PostAsJsonAsync(
            "/api/v1/quotations",
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            "QUOTATION_ITEMS_REQUIRED",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Create_WithInvalidValidityDate_ReturnsBadRequest()
    {
        var customer =
            await SeedCustomerAsync();

        using var client =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.Manage);

        var request =
            CreateRequest(customer.Id);

        request = request with
        {
            ValidUntilDate =
                request.IssueDate.AddDays(-1)
        };

        var response = await client.PostAsJsonAsync(
            "/api/v1/quotations",
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            "INVALID_VALID_UNTIL_DATE",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Create_WithInvalidQuantity_ReturnsBadRequest()
    {
        var customer =
            await SeedCustomerAsync();

        using var client =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.Manage);

        var request =
            CreateRequest(customer.Id) with
            {
                Items =
                [
                    new QuotationItemRequest(
                        null,
                        "TEST-001",
                        "Concepto inválido",
                        0m,
                        1000m,
                        16m)
                ]
            };

        var response = await client.PostAsJsonAsync(
            "/api/v1/quotations",
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            "INVALID_ITEM_QUANTITY",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Update_Draft_RecalculatesTotals()
    {
        var customer =
            await SeedCustomerAsync();

        await SeedConditionAsync(
            customer.Id,
            discountPercent: 10m);

        using var client =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.Manage);

        var quotation =
            await CreateQuotationAsync(
                client,
                customer.Id);

        var update =
            UpdateRequest(
                customer.Id,
                quantity: 3m,
                unitPrice: 500m,
                taxRate: 16m);

        var response = await client.PutAsJsonAsync(
            $"/api/v1/quotations/{quotation.Id}",
            update);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result =
            await response.Content
                .ReadFromJsonAsync<QuotationResponse>();

        Assert.NotNull(result);

        Assert.Equal(
            1500m,
            result.Subtotal);

        Assert.Equal(
            150m,
            result.DiscountAmount);

        Assert.Equal(
            216m,
            result.TaxAmount);

        Assert.Equal(
            1566m,
            result.Total);
    }

    [Fact]
    public async Task Update_SameCustomer_PreservesOriginalCommercialSnapshot()
    {
        var customer =
            await SeedCustomerAsync();

        await SeedConditionAsync(
            customer.Id,
            discountPercent: 10m,
            creditEnabled: true,
            creditDays: 30,
            creditLimit: 50000m);

        using var client =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.Manage);

        var quotation =
            await CreateQuotationAsync(
                client,
                customer.Id);

        await _factory.ExecuteDbContextAsync(
            async dbContext =>
            {
                var condition =
                    await dbContext
                        .CommercialConditions
                        .SingleAsync(
                            item =>
                                item.OpticalCustomerId ==
                                customer.Id);

                condition.DiscountPercent = 25m;
                condition.CreditDays = 60;
                condition.CreditLimit = 150000m;

                await dbContext
                    .SaveChangesAsync();
            });

        var response = await client.PutAsJsonAsync(
            $"/api/v1/quotations/{quotation.Id}",
            UpdateRequest(customer.Id));

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result =
            await response.Content
                .ReadFromJsonAsync<QuotationResponse>();

        Assert.NotNull(result);

        Assert.Equal(
            10m,
            result.DiscountPercentApplied);

        Assert.Equal(
            30,
            result.CreditDaysApplied);

        Assert.Equal(
            50000m,
            result.CreditLimitApplied);
    }

    [Fact]
    public async Task Update_ChangingCustomer_RefreshesCommercialSnapshot()
    {
        var firstCustomer =
            await SeedCustomerAsync();

        var secondCustomer =
            await SeedCustomerAsync();

        await SeedConditionAsync(
            firstCustomer.Id,
            discountPercent: 10m,
            creditDays: 30,
            creditLimit: 50000m);

        await SeedConditionAsync(
            secondCustomer.Id,
            discountPercent: 20m,
            creditDays: 45,
            creditLimit: 90000m);

        using var client =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.Manage);

        var quotation =
            await CreateQuotationAsync(
                client,
                firstCustomer.Id);

        var response = await client.PutAsJsonAsync(
            $"/api/v1/quotations/{quotation.Id}",
            UpdateRequest(secondCustomer.Id));

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result =
            await response.Content
                .ReadFromJsonAsync<QuotationResponse>();

        Assert.NotNull(result);

        Assert.Equal(
            secondCustomer.Id,
            result.OpticalCustomerId);

        Assert.Equal(
            20m,
            result.DiscountPercentApplied);

        Assert.Equal(
            45,
            result.CreditDaysApplied);

        Assert.Equal(
            90000m,
            result.CreditLimitApplied);
    }

    [Fact]
    public async Task Update_SentQuotation_ReturnsConflict()
    {
        var customer =
            await SeedCustomerAsync();

        using var client =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.Manage);

        var quotation =
            await CreateQuotationAsync(
                client,
                customer.Id);

        var statusResponse =
            await client.PatchAsJsonAsync(
                $"/api/v1/quotations/{quotation.Id}/status",
                new UpdateQuotationStatusRequest(
                    "Sent"));

        Assert.Equal(
            HttpStatusCode.OK,
            statusResponse.StatusCode);

        var updateResponse =
            await client.PutAsJsonAsync(
                $"/api/v1/quotations/{quotation.Id}",
                UpdateRequest(customer.Id));

        Assert.Equal(
            HttpStatusCode.Conflict,
            updateResponse.StatusCode);

        Assert.Equal(
            "QUOTATION_NOT_EDITABLE",
            await updateResponse
                .ReadErrorCodeAsync());
    }

    [Fact]
    public async Task UpdateStatus_ValidTransitions_Work()
    {
        var customer =
            await SeedCustomerAsync();

        using var client =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.Manage);

        var quotation =
            await CreateQuotationAsync(
                client,
                customer.Id);

        var sentResponse =
            await client.PatchAsJsonAsync(
                $"/api/v1/quotations/{quotation.Id}/status",
                new UpdateQuotationStatusRequest(
                    "Sent"));

        Assert.Equal(
            HttpStatusCode.OK,
            sentResponse.StatusCode);

        var sent =
            await sentResponse.Content
                .ReadFromJsonAsync<QuotationResponse>();

        Assert.NotNull(sent);

        Assert.Equal(
            "Sent",
            sent.Status);

        var acceptedResponse =
            await client.PatchAsJsonAsync(
                $"/api/v1/quotations/{quotation.Id}/status",
                new UpdateQuotationStatusRequest(
                    "Accepted"));

        Assert.Equal(
            HttpStatusCode.OK,
            acceptedResponse.StatusCode);

        var accepted =
            await acceptedResponse.Content
                .ReadFromJsonAsync<QuotationResponse>();

        Assert.NotNull(accepted);

        Assert.Equal(
            "Accepted",
            accepted.Status);
    }

    [Fact]
    public async Task UpdateStatus_InvalidTransition_ReturnsConflict()
    {
        var customer =
            await SeedCustomerAsync();

        using var client =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.Manage);

        var quotation =
            await CreateQuotationAsync(
                client,
                customer.Id);

        var response =
            await client.PatchAsJsonAsync(
                $"/api/v1/quotations/{quotation.Id}/status",
                new UpdateQuotationStatusRequest(
                    "Accepted"));

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);

        Assert.Equal(
            "INVALID_STATUS_TRANSITION",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task UpdateStatus_CannotSetConvertedToOrderManually()
    {
        var customer =
            await SeedCustomerAsync();

        using var client =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.Manage);

        var quotation =
            await CreateQuotationAsync(
                client,
                customer.Id);

        var response =
            await client.PatchAsJsonAsync(
                $"/api/v1/quotations/{quotation.Id}/status",
                new UpdateQuotationStatusRequest(
                    "ConvertedToOrder"));

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);

        Assert.Equal(
            "ORDER_CONVERSION_REQUIRED",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Permissions_AreEnforced()
    {
        var customer =
            await SeedCustomerAsync();

        using var viewClient =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.View);

        var createResponse =
            await viewClient.PostAsJsonAsync(
                "/api/v1/quotations",
                CreateRequest(customer.Id));

        Assert.Equal(
            HttpStatusCode.Forbidden,
            createResponse.StatusCode);

        using var manageClient =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.Manage);

        var getResponse =
            await manageClient.GetAsync(
                "/api/v1/quotations");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            getResponse.StatusCode);
    }

    [Fact]
    public async Task Update_CreatesAuditLog()
    {
        var customer =
            await SeedCustomerAsync();

        using var client =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.Manage);

        var quotation =
            await CreateQuotationAsync(
                client,
                customer.Id);

        var response = await client.PutAsJsonAsync(
            $"/api/v1/quotations/{quotation.Id}",
            UpdateRequest(
                customer.Id,
                quantity: 2m,
                unitPrice: 750m));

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
                                nameof(Quotation) &&
                            log.EntityId ==
                                quotation.Id.ToString() &&
                            log.Action ==
                                "MODIFIED"));

        Assert.Equal(
            "PUT",
            audit.HttpMethod);

        Assert.Equal(
            $"/api/v1/quotations/{quotation.Id}",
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

    private async Task<Patient>
        SeedPatientAsync(
            Guid customerId,
            bool isActive = true)
    {
        var patient =
            TestData.CreatePatient(
                customerId,
                isActive);

        await _factory.ExecuteDbContextAsync(
            async dbContext =>
            {
                dbContext.Patients
                    .Add(patient);

                await dbContext
                    .SaveChangesAsync();
            });

        return patient;
    }

    private async Task<CommercialCondition>
        SeedConditionAsync(
            Guid customerId,
            decimal discountPercent = 10m,
            bool creditEnabled = true,
            int creditDays = 30,
            decimal creditLimit = 50000m)
    {
        var condition =
            TestData.CreateCommercialCondition(
                customerId,
                isActive: true,
                discountPercent:
                    discountPercent,
                creditEnabled:
                    creditEnabled,
                creditDays:
                    creditDays,
                creditLimit:
                    creditLimit);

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

    private async Task<QuotationResponse>
        CreateQuotationAsync(
            HttpClient client,
            Guid customerId,
            Guid? patientId = null)
    {
        var response =
            await client.PostAsJsonAsync(
                "/api/v1/quotations",
                CreateRequest(
                    customerId,
                    patientId));

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var quotation =
            await response.Content
                .ReadFromJsonAsync<QuotationResponse>();

        Assert.NotNull(quotation);

        return quotation;
    }

    private static CreateQuotationRequest
        CreateRequest(
            Guid customerId,
            Guid? patientId = null,
            decimal quantity = 1m,
            decimal unitPrice = 1000m,
            decimal taxRate = 16m)
    {
        var today =
            DateOnly.FromDateTime(
                DateTime.UtcNow);

        return new CreateQuotationRequest(
            customerId,
            patientId,
            today,
            today.AddDays(15),
            "Cotización de prueba",
            [
                new QuotationItemRequest(
                    null,
                    "TEST-001",
                    "Concepto de prueba",
                    quantity,
                    unitPrice,
                    taxRate)
            ]);
    }

    private static UpdateQuotationRequest
        UpdateRequest(
            Guid customerId,
            Guid? patientId = null,
            decimal quantity = 1m,
            decimal unitPrice = 1000m,
            decimal taxRate = 16m)
    {
        var today =
            DateOnly.FromDateTime(
                DateTime.UtcNow);

        return new UpdateQuotationRequest(
            customerId,
            patientId,
            today,
            today.AddDays(20),
            "Cotización actualizada",
            [
                new QuotationItemRequest(
                    null,
                    "TEST-002",
                    "Concepto actualizado",
                    quantity,
                    unitPrice,
                    taxRate)
            ]);
    }
}
