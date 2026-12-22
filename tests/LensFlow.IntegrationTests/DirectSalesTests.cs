using System.Net;
using System.Net.Http.Json;
using LensFlow.Api.Contracts.Orders;
using LensFlow.Application.Common.Authorization;
using LensFlow.Domain.Sales;
using LensFlow.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.IntegrationTests;

public sealed class DirectSalesTests
    : IClassFixture<LensFlowWebApplicationFactory>
{
    private readonly LensFlowWebApplicationFactory _factory;

    public DirectSalesTests(
        LensFlowWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CreateDirectSale_CreatesConfirmedOrder()
    {
        var data = await SeedSalesDataAsync();
        using var client = await CreateManageClientAsync();

        var response = await CreateAsync(
            client,
            CreateRequest(data.Customer.Id, data.Patient.Id));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await ReadOrderAsync(response);
        Assert.Equal("Confirmed", order.Status);
        Assert.NotNull(order.ConfirmedAtUtc);
        Assert.StartsWith(
            $"PED-{DateTime.UtcNow:yyyyMMdd}-",
            order.Folio,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task CreateDirectSale_SetsOriginDirectSale()
    {
        var data = await SeedSalesDataAsync();
        using var client = await CreateManageClientAsync();

        var order = await ReadOrderAsync(await CreateAsync(
            client,
            CreateRequest(data.Customer.Id)));

        Assert.Equal("DirectSale", order.Origin);
    }

    [Fact]
    public async Task CreateDirectSale_HasNullQuotationId()
    {
        var data = await SeedSalesDataAsync();
        using var client = await CreateManageClientAsync();

        var order = await ReadOrderAsync(await CreateAsync(
            client,
            CreateRequest(data.Customer.Id)));

        Assert.Null(order.QuotationId);
    }

    [Fact]
    public async Task CreateDirectSale_CopiesCustomer()
    {
        var data = await SeedSalesDataAsync();
        using var client = await CreateManageClientAsync();

        var order = await ReadOrderAsync(await CreateAsync(
            client,
            CreateRequest(data.Customer.Id)));

        Assert.Equal(data.Customer.Id, order.OpticalCustomerId);
        Assert.Equal(data.Customer.Code, order.OpticalCustomerCode);
        Assert.Equal(
            data.Customer.TradeName,
            order.OpticalCustomerTradeName);
    }

    [Fact]
    public async Task CreateDirectSale_CopiesPatient()
    {
        var data = await SeedSalesDataAsync();
        using var client = await CreateManageClientAsync();

        var order = await ReadOrderAsync(await CreateAsync(
            client,
            CreateRequest(data.Customer.Id, data.Patient.Id)));

        Assert.Equal(data.Patient.Id, order.PatientId);
        Assert.Contains(
            data.Patient.FirstName,
            order.PatientName,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task CreateDirectSale_WithoutPatient_IsAllowed()
    {
        var data = await SeedSalesDataAsync();
        using var client = await CreateManageClientAsync();

        var response = await CreateAsync(
            client,
            CreateRequest(data.Customer.Id));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Null((await ReadOrderAsync(response)).PatientId);
    }

    [Fact]
    public async Task CreateDirectSale_SnapshotsCommercialCondition()
    {
        var data = await SeedSalesDataAsync(
            discountPercent: 12.5m,
            creditDays: 45,
            creditLimit: 98765.43m);
        using var client = await CreateManageClientAsync();

        var order = await ReadOrderAsync(await CreateAsync(
            client,
            CreateRequest(data.Customer.Id)));

        Assert.Equal(12.5m, order.DiscountPercentApplied);
        Assert.True(order.CreditEnabledApplied);
        Assert.Equal(45, order.CreditDaysApplied);
        Assert.Equal(98765.43m, order.CreditLimitApplied);

        await _factory.ExecuteDbContextAsync(async dbContext =>
        {
            var condition = await dbContext.CommercialConditions
                .SingleAsync(item => item.Id == data.Condition!.Id);
            condition.DiscountPercent = 1m;
            condition.CreditDays = 7;
            await dbContext.SaveChangesAsync();
        });

        var stored = await _factory.ExecuteDbContextAsync(
            dbContext => dbContext.SalesOrders
                .AsNoTracking()
                .SingleAsync(item => item.Id == order.Id));
        Assert.Equal(12.5m, stored.DiscountPercentApplied);
        Assert.Equal(45, stored.CreditDaysApplied);
    }

    [Fact]
    public async Task CreateDirectSale_WithoutCommercialCondition_UsesDefaults()
    {
        var data = await SeedSalesDataAsync(includeCondition: false);
        using var client = await CreateManageClientAsync();

        var order = await ReadOrderAsync(await CreateAsync(
            client,
            CreateRequest(data.Customer.Id)));

        Assert.Equal(0m, order.DiscountPercentApplied);
        Assert.False(order.CreditEnabledApplied);
        Assert.Equal(0, order.CreditDaysApplied);
        Assert.Equal(0m, order.CreditLimitApplied);
    }

    [Fact]
    public async Task CreateDirectSale_UsesCatalogBackendPrice()
    {
        var data = await SeedSalesDataAsync();
        using var client = await CreateManageClientAsync();

        var order = await ReadOrderAsync(await CreateAsync(
            client,
            CreateRequest(
                data.Customer.Id,
                items: [CatalogRequest(data.CatalogItem.Id)])));

        var item = Assert.Single(order.Items);
        Assert.Equal(data.CatalogItem.SalePriceBeforeTax, item.UnitPrice);
        Assert.Equal(data.CatalogItem.TaxRatePercent, item.TaxRate);
    }

    [Fact]
    public async Task CreateDirectSale_IgnoresFrontendCatalogPrice()
    {
        var data = await SeedSalesDataAsync();
        using var client = await CreateManageClientAsync();
        var requestItem = CatalogRequest(data.CatalogItem.Id) with
        {
            ItemCode = "MANIPULATED",
            Description = "Manipulated description",
            UnitPrice = 0.01m,
            TaxRate = 99m
        };

        var order = await ReadOrderAsync(await CreateAsync(
            client,
            CreateRequest(data.Customer.Id, items: [requestItem])));

        var item = Assert.Single(order.Items);
        Assert.Equal(data.CatalogItem.SalePriceBeforeTax, item.UnitPrice);
        Assert.Equal("CAT-9001", item.ItemCode);
        Assert.DoesNotContain("Manipulated", item.Description);
    }

    [Fact]
    public async Task CreateDirectSale_PreservesProductId()
    {
        var data = await SeedSalesDataAsync();
        using var client = await CreateManageClientAsync();

        var order = await ReadOrderAsync(await CreateAsync(
            client,
            CreateRequest(
                data.Customer.Id,
                items: [CatalogRequest(data.CatalogItem.Id)])));

        Assert.Equal(
            data.CatalogItem.Id,
            Assert.Single(order.Items).ProductId);
    }

    [Fact]
    public async Task CreateDirectSale_AllowsManualItem()
    {
        var data = await SeedSalesDataAsync();
        using var client = await CreateManageClientAsync();
        var manual = new CreateDirectSaleItemRequest(
            null,
            "EXT-01",
            "Concepto extraordinario",
            2m,
            80m,
            16m);

        var order = await ReadOrderAsync(await CreateAsync(
            client,
            CreateRequest(data.Customer.Id, items: [manual])));

        var item = Assert.Single(order.Items);
        Assert.Null(item.ProductId);
        Assert.Equal("EXT-01", item.ItemCode);
        Assert.Equal("Concepto extraordinario", item.Description);
    }

    [Fact]
    public async Task CreateDirectSale_InactiveCatalogItem_ReturnsError()
    {
        var data = await SeedSalesDataAsync(catalogActive: false);
        using var client = await CreateManageClientAsync();

        var response = await CreateAsync(
            client,
            CreateRequest(
                data.Customer.Id,
                items: [CatalogRequest(data.CatalogItem.Id)]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "CATALOG_ITEM_NOT_FOUND",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task CreateDirectSale_InactiveCustomer_ReturnsError()
    {
        var data = await SeedSalesDataAsync(customerActive: false);
        using var client = await CreateManageClientAsync();

        var response = await CreateAsync(
            client,
            CreateRequest(data.Customer.Id));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "CUSTOMER_INACTIVE",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task CreateDirectSale_InvalidPatientCustomer_ReturnsError()
    {
        var data = await SeedSalesDataAsync();
        var otherCustomer = TestData.CreateOpticalCustomer();
        await _factory.ExecuteDbContextAsync(async dbContext =>
        {
            dbContext.OpticalCustomers.Add(otherCustomer);
            await dbContext.SaveChangesAsync();
        });
        using var client = await CreateManageClientAsync();

        var response = await CreateAsync(
            client,
            CreateRequest(otherCustomer.Id, data.Patient.Id));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "PATIENT_CUSTOMER_MISMATCH",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task CreateDirectSale_RecalculatesTotalsCorrectly()
    {
        var data = await SeedSalesDataAsync(discountPercent: 10m);
        using var client = await CreateManageClientAsync();
        var item = new CreateDirectSaleItemRequest(
            null,
            null,
            "Cálculo",
            2m,
            100m,
            16m);

        var order = await ReadOrderAsync(await CreateAsync(
            client,
            CreateRequest(data.Customer.Id, items: [item])));

        Assert.Equal(200m, order.Subtotal);
        Assert.Equal(20m, order.DiscountAmount);
        Assert.Equal(28.8m, order.TaxAmount);
        Assert.Equal(208.8m, order.Total);
        Assert.Equal(208.8m, Assert.Single(order.Items).Total);
    }

    [Fact]
    public async Task CreateDirectSale_CreatesAuditLog()
    {
        var data = await SeedSalesDataAsync();
        using var client = await CreateManageClientAsync();

        var order = await ReadOrderAsync(await CreateAsync(
            client,
            CreateRequest(data.Customer.Id)));

        var auditExists = await _factory.ExecuteDbContextAsync(
            dbContext => dbContext.AuditLogs.AsNoTracking().AnyAsync(log =>
                log.EntityName == nameof(SalesOrder) &&
                log.EntityId == order.Id.ToString() &&
                log.Action == "ADDED" &&
                log.HttpMethod == "POST" &&
                log.RequestPath == "/api/v1/orders/direct-sale"));
        Assert.True(auditExists);
    }

    [Fact]
    public async Task CreateDirectSale_IsTransactional()
    {
        var data = await SeedSalesDataAsync();
        using var client = await CreateManageClientAsync();

        await _factory.ExecuteDbContextAsync(
            dbContext => dbContext.Database.ExecuteSqlRawAsync(
                """
                CREATE TRIGGER FailDirectSaleItem
                BEFORE INSERT ON SalesOrderItems
                BEGIN
                    SELECT RAISE(ABORT, 'forced test failure');
                END;
                """));

        HttpResponseMessage? response = null;

        try
        {
            var exception = await Record.ExceptionAsync(async () =>
            {
                response = await CreateAsync(
                    client,
                    CreateRequest(data.Customer.Id));
            });

            Assert.True(
                exception is not null ||
                response is { IsSuccessStatusCode: false });
        }
        finally
        {
            await _factory.ExecuteDbContextAsync(
                dbContext => dbContext.Database.ExecuteSqlRawAsync(
                    "DROP TRIGGER IF EXISTS FailDirectSaleItem;"));
        }

        var exists = await _factory.ExecuteDbContextAsync(
            dbContext => dbContext.SalesOrders.AnyAsync(order =>
                order.OpticalCustomerId == data.Customer.Id));
        Assert.False(exists);
    }

    [Fact]
    public async Task CreateDirectSale_RequiresOrdersManage()
    {
        var data = await SeedSalesDataAsync();
        using var anonymous = _factory.CreateAnonymousClient();
        using var viewClient =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Orders.View);
        var request = CreateRequest(data.Customer.Id);

        var anonymousResponse = await CreateAsync(anonymous, request);
        var forbiddenResponse = await CreateAsync(viewClient, request);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            anonymousResponse.StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            forbiddenResponse.StatusCode);
    }

    [Fact]
    public async Task CreateDirectSale_CustomerNotFound_ReturnsError()
    {
        using var client = await CreateManageClientAsync();

        var response = await CreateAsync(
            client,
            CreateRequest(Guid.NewGuid()));

        Assert.Equal("CUSTOMER_NOT_FOUND", await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task CreateDirectSale_PatientNotFound_ReturnsError()
    {
        var data = await SeedSalesDataAsync();
        using var client = await CreateManageClientAsync();

        var response = await CreateAsync(
            client,
            CreateRequest(data.Customer.Id, Guid.NewGuid()));

        Assert.Equal("PATIENT_NOT_FOUND", await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task CreateDirectSale_InactivePatient_ReturnsError()
    {
        var data = await SeedSalesDataAsync(patientActive: false);
        using var client = await CreateManageClientAsync();

        var response = await CreateAsync(
            client,
            CreateRequest(data.Customer.Id, data.Patient.Id));

        Assert.Equal("PATIENT_INACTIVE", await response.ReadErrorCodeAsync());
    }

    [Theory]
    [InlineData(-1, 10, 16, "INVALID_ITEM_QUANTITY")]
    [InlineData(1, -1, 16, "INVALID_ITEM_PRICE")]
    [InlineData(1, 10, 101, "INVALID_ITEM_TAX_RATE")]
    public async Task CreateDirectSale_InvalidManualItem_ReturnsError(
        decimal quantity,
        decimal unitPrice,
        decimal taxRate,
        string expectedCode)
    {
        var data = await SeedSalesDataAsync();
        using var client = await CreateManageClientAsync();
        var item = new CreateDirectSaleItemRequest(
            null,
            null,
            "Manual",
            quantity,
            unitPrice,
            taxRate);

        var response = await CreateAsync(
            client,
            CreateRequest(data.Customer.Id, items: [item]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(expectedCode, await response.ReadErrorCodeAsync());
    }

    private Task<HttpClient> CreateManageClientAsync()
    {
        return _factory.CreateClientWithPermissionsAsync(
            Permissions.Orders.Manage);
    }

    private static Task<HttpResponseMessage> CreateAsync(
        HttpClient client,
        CreateDirectSaleRequest request)
    {
        return client.PostAsJsonAsync(
            "/api/v1/orders/direct-sale",
            request);
    }

    private static async Task<OrderResponse> ReadOrderAsync(
        HttpResponseMessage response)
    {
        var result = await response.Content
            .ReadFromJsonAsync<OrderResponse>();
        Assert.NotNull(result);
        return result;
    }

    private static CreateDirectSaleRequest CreateRequest(
        Guid customerId,
        Guid? patientId = null,
        ICollection<CreateDirectSaleItemRequest>? items = null)
    {
        return new CreateDirectSaleRequest(
            customerId,
            patientId,
            DateOnly.FromDateTime(DateTime.UtcNow),
            "Venta directa de prueba",
            items ??
            [
                new CreateDirectSaleItemRequest(
                    null,
                    "MAN-01",
                    "Concepto manual",
                    1m,
                    100m,
                    16m)
            ]);
    }

    private static CreateDirectSaleItemRequest CatalogRequest(
        Guid productId)
    {
        return new CreateDirectSaleItemRequest(
            productId,
            "CLIENT-CODE",
            "Client description",
            1m,
            1m,
            1m);
    }

    private async Task<SalesData> SeedSalesDataAsync(
        bool customerActive = true,
        bool patientActive = true,
        bool catalogActive = true,
        bool includeCondition = true,
        decimal discountPercent = 10m,
        int creditDays = 30,
        decimal creditLimit = 50000m)
    {
        var customer = TestData.CreateOpticalCustomer(customerActive);
        var patient = TestData.CreatePatient(customer.Id, patientActive);
        var condition = includeCondition
            ? TestData.CreateCommercialCondition(
                customer.Id,
                discountPercent: discountPercent,
                creditDays: creditDays,
                creditLimit: creditLimit)
            : null;
        var catalogItem = new SalesCatalogItem
        {
            Id = Guid.NewGuid(),
            SourceCatalogId = 9001,
            OriginalCategory = "Lentes",
            SelectionComplete = "Monofocal | CR-39 | LensFlow",
            Type = "Lente",
            LensType = "Monofocal",
            Material = "CR-39",
            BrandLine = "LensFlow",
            SubBrand = "Prueba",
            Product = "Producto de prueba",
            Treatment = "Antirreflejante",
            SalePriceBeforeTax = 123.45m,
            TaxRatePercent = 16m,
            SalePriceWithTax = 143.202m,
            UnitNote = "Pieza",
            SourcePage = 1,
            IsActive = catalogActive,
            CreatedAtUtc = DateTime.UtcNow
        };

        await _factory.ExecuteDbContextAsync(async dbContext =>
        {
            dbContext.OpticalCustomers.Add(customer);
            dbContext.Patients.Add(patient);

            if (condition is not null)
            {
                dbContext.CommercialConditions.Add(condition);
            }

            var existingCatalogItem = await dbContext.SalesCatalogItems
                .SingleOrDefaultAsync(item =>
                    item.SourceCatalogId == catalogItem.SourceCatalogId);

            if (existingCatalogItem is null)
            {
                dbContext.SalesCatalogItems.Add(catalogItem);
            }
            else
            {
                catalogItem = existingCatalogItem;
                catalogItem.IsActive = catalogActive;
                catalogItem.SalePriceBeforeTax = 123.45m;
                catalogItem.TaxRatePercent = 16m;
            }

            await dbContext.SaveChangesAsync();
        });

        return new SalesData(
            customer,
            patient,
            condition,
            catalogItem);
    }

    private sealed record SalesData(
        OpticalCustomer Customer,
        Patient Patient,
        CommercialCondition? Condition,
        SalesCatalogItem CatalogItem);
}
