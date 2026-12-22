using System.Net;
using System.Net.Http.Json;
using LensFlow.Api.Contracts.Orders;
using LensFlow.Api.Contracts.SalesHistory;
using LensFlow.Application.Common.Authorization;
using LensFlow.Domain.Sales;
using LensFlow.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.IntegrationTests;

public sealed class SalesHistoryTests
    : IClassFixture<LensFlowWebApplicationFactory>
{
    private readonly LensFlowWebApplicationFactory _factory;

    public SalesHistoryTests(
        LensFlowWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetHistory_RequiresPermission()
    {
        using var anonymous = _factory.CreateAnonymousClient();
        using var unrelated =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Orders.View);
        using var allowed = await CreateHistoryClientAsync();

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await anonymous.GetAsync("/api/v1/sales-history")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await unrelated.GetAsync("/api/v1/sales-history")).StatusCode);
        Assert.Equal(
            HttpStatusCode.OK,
            (await allowed.GetAsync("/api/v1/sales-history")).StatusCode);
    }

    [Fact]
    public async Task GetHistory_ReturnsQuotationOrders()
    {
        var order = await SeedOrderAsync(includeQuotation: true);

        var entries = await GetHistoryAsync(
            $"?search={order.Folio}");

        var entry = Assert.Single(entries);
        Assert.Equal("Quotation", entry.Origin);
        Assert.Equal(order.Id, entry.OrderId);
    }

    [Fact]
    public async Task GetHistory_ReturnsDirectSales()
    {
        var order = await SeedOrderAsync();

        var entry = Assert.Single(await GetHistoryAsync(
            $"?search={order.Folio}"));

        Assert.Equal("DirectSale", entry.Origin);
    }

    [Fact]
    public async Task GetHistory_IncludesCancelledOrders()
    {
        var order = await SeedOrderAsync(
            status: SalesOrderStatus.Cancelled);

        var entry = Assert.Single(await GetHistoryAsync(
            $"?search={order.Folio}"));

        Assert.Equal("Cancelled", entry.Status);
    }

    [Fact]
    public async Task GetHistory_DoesNotIncludeUnconvertedQuotation()
    {
        var quotation = await SeedUnconvertedQuotationAsync();

        var entries = await GetHistoryAsync(
            $"?search={quotation.Folio}");

        Assert.Empty(entries);
    }

    [Fact]
    public async Task GetHistory_ReturnsCustomerData()
    {
        var order = await SeedOrderAsync();

        var entry = Assert.Single(await GetHistoryAsync(
            $"?search={order.Folio}"));

        Assert.Equal(order.OpticalCustomerId, entry.OpticalCustomerId);
        Assert.Equal(order.OpticalCustomer.Code, entry.OpticalCustomerCode);
        Assert.Equal(
            order.OpticalCustomer.TradeName,
            entry.OpticalCustomerTradeName);
    }

    [Fact]
    public async Task GetHistory_ReturnsPatientData()
    {
        var order = await SeedOrderAsync(includePatient: true);

        var entry = Assert.Single(await GetHistoryAsync(
            $"?search={order.Folio}"));

        Assert.Equal(order.PatientId, entry.PatientId);
        Assert.Contains(
            order.Patient!.FirstName,
            entry.PatientName,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetHistory_ReturnsQuotationFolio()
    {
        var order = await SeedOrderAsync(includeQuotation: true);

        var entry = Assert.Single(await GetHistoryAsync(
            $"?search={order.Folio}"));

        Assert.Equal(order.QuotationId, entry.QuotationId);
        Assert.Equal(order.Quotation!.Folio, entry.QuotationFolio);
    }

    [Fact]
    public async Task GetHistory_DirectSaleHasNullQuotation()
    {
        var order = await SeedOrderAsync();

        var entry = Assert.Single(await GetHistoryAsync(
            $"?search={order.Folio}"));

        Assert.Null(entry.QuotationId);
        Assert.Null(entry.QuotationFolio);
    }

    [Fact]
    public async Task GetHistory_FiltersByDateRange()
    {
        var customer = TestData.CreateOpticalCustomer();
        var included = CreateOrder(
            customer,
            new DateOnly(2026, 6, 15));
        var before = CreateOrder(
            customer,
            new DateOnly(2026, 6, 1));
        var after = CreateOrder(
            customer,
            new DateOnly(2026, 6, 30));
        await SaveAsync(customer, included, before, after);

        var entries = await GetHistoryAsync(
            $"?from=2026-06-10&to=2026-06-20&customerId={customer.Id}");

        Assert.Equal(included.Id, Assert.Single(entries).OrderId);
    }

    [Fact]
    public async Task GetHistory_FiltersByCustomer()
    {
        var order = await SeedOrderAsync();

        var entries = await GetHistoryAsync(
            $"?customerId={order.OpticalCustomerId}");

        Assert.All(entries, entry =>
            Assert.Equal(order.OpticalCustomerId, entry.OpticalCustomerId));
        Assert.Contains(entries, entry => entry.OrderId == order.Id);
    }

    [Fact]
    public async Task GetHistory_FiltersByPatient()
    {
        var order = await SeedOrderAsync(includePatient: true);

        var entries = await GetHistoryAsync(
            $"?patientId={order.PatientId}");

        Assert.Equal(order.Id, Assert.Single(entries).OrderId);
    }

    [Fact]
    public async Task GetHistory_FiltersByOrigin()
    {
        var order = await SeedOrderAsync(includeQuotation: true);

        var entries = await GetHistoryAsync("?origin=Quotation");

        Assert.Contains(entries, entry => entry.OrderId == order.Id);
        Assert.All(entries, entry => Assert.Equal("Quotation", entry.Origin));
    }

    [Fact]
    public async Task GetHistory_FiltersByStatus()
    {
        var order = await SeedOrderAsync(status: SalesOrderStatus.Ready);

        var entries = await GetHistoryAsync("?status=Ready");

        Assert.Contains(entries, entry => entry.OrderId == order.Id);
        Assert.All(entries, entry => Assert.Equal("Ready", entry.Status));
    }

    [Fact]
    public async Task GetHistory_SearchesOrderFolio()
    {
        var order = await SeedOrderAsync();

        var entry = Assert.Single(await GetHistoryAsync(
            $"?search={order.Folio}"));

        Assert.Equal(order.Id, entry.OrderId);
    }

    [Fact]
    public async Task GetHistory_SearchesQuotationFolio()
    {
        var order = await SeedOrderAsync(includeQuotation: true);

        var entry = Assert.Single(await GetHistoryAsync(
            $"?search={order.Quotation!.Folio}"));

        Assert.Equal(order.Id, entry.OrderId);
    }

    [Fact]
    public async Task GetHistory_SearchesCustomer()
    {
        var order = await SeedOrderAsync();

        var byCode = await GetHistoryAsync(
            $"?search={order.OpticalCustomer.Code}");
        var byName = await GetHistoryAsync(
            $"?search={order.OpticalCustomer.TradeName}");

        Assert.Contains(byCode, entry => entry.OrderId == order.Id);
        Assert.Contains(byName, entry => entry.OrderId == order.Id);
    }

    [Fact]
    public async Task GetHistory_SearchesPatient()
    {
        var order = await SeedOrderAsync(includePatient: true);

        var entries = await GetHistoryAsync(
            $"?search={order.Patient!.LastName}");

        Assert.Contains(entries, entry => entry.OrderId == order.Id);
    }

    [Fact]
    public async Task GetHistory_InvalidDateRange_Returns400()
    {
        var response = await GetResponseAsync(
            "?from=2026-12-31&to=2026-01-01");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_DATE_RANGE", await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task GetHistory_InvalidOrigin_Returns400()
    {
        var response = await GetResponseAsync("?origin=Unknown");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_ORDER_ORIGIN", await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task GetHistory_InvalidStatus_Returns400()
    {
        var response = await GetResponseAsync("?status=Unknown");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_ORDER_STATUS", await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task GetById_ReturnsOrderDetail()
    {
        var order = await SeedOrderAsync(
            includePatient: true,
            includeQuotation: true,
            includeItem: true);
        using var client = await CreateHistoryClientAsync();

        var response = await client.GetAsync(
            $"/api/v1/sales-history/{order.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var detail = await response.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.NotNull(detail);
        Assert.Equal(order.Id, detail.Id);
        Assert.Single(detail.Items);
    }

    [Fact]
    public async Task GetById_NotFound()
    {
        using var client = await CreateHistoryClientAsync();

        var response = await client.GetAsync(
            $"/api/v1/sales-history/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("ORDER_NOT_FOUND", await response.ReadErrorCodeAsync());
    }

    private Task<HttpClient> CreateHistoryClientAsync()
    {
        return _factory.CreateClientWithPermissionsAsync(
            Permissions.SalesHistory.View);
    }

    private async Task<SalesHistoryEntryResponse[]> GetHistoryAsync(
        string query = "")
    {
        using var response = await GetResponseAsync(query);
        response.EnsureSuccessStatusCode();
        var entries = await response.Content
            .ReadFromJsonAsync<SalesHistoryEntryResponse[]>();
        Assert.NotNull(entries);
        return entries;
    }

    private async Task<HttpResponseMessage> GetResponseAsync(
        string query)
    {
        using var client = await CreateHistoryClientAsync();
        return await client.GetAsync($"/api/v1/sales-history{query}");
    }

    private async Task<SalesOrder> SeedOrderAsync(
        SalesOrderStatus status = SalesOrderStatus.Confirmed,
        bool includePatient = false,
        bool includeQuotation = false,
        bool includeItem = false)
    {
        var customer = TestData.CreateOpticalCustomer();
        var patient = includePatient
            ? TestData.CreatePatient(customer.Id)
            : null;
        var order = CreateOrder(
            customer,
            DateOnly.FromDateTime(DateTime.UtcNow),
            status,
            patient,
            includeQuotation);

        if (includeItem)
        {
            order.Items.Add(new SalesOrderItem
            {
                Id = Guid.NewGuid(),
                SalesOrderId = order.Id,
                SalesOrder = order,
                ItemCode = "HIST-01",
                Description = "Concepto histórico",
                Quantity = 1m,
                UnitPrice = 100m,
                TaxRate = 16m,
                Subtotal = 100m,
                TaxAmount = 16m,
                Total = 116m
            });
        }

        await _factory.ExecuteDbContextAsync(async dbContext =>
        {
            dbContext.OpticalCustomers.Add(customer);
            if (patient is not null)
            {
                dbContext.Patients.Add(patient);
            }
            if (order.Quotation is not null)
            {
                dbContext.Quotations.Add(order.Quotation);
            }
            dbContext.SalesOrders.Add(order);
            await dbContext.SaveChangesAsync();
        });

        return order;
    }

    private static SalesOrder CreateOrder(
        OpticalCustomer customer,
        DateOnly date,
        SalesOrderStatus status = SalesOrderStatus.Confirmed,
        Patient? patient = null,
        bool includeQuotation = false)
    {
        var now = DateTime.UtcNow;
        Quotation? quotation = null;

        if (includeQuotation)
        {
            quotation = new Quotation
            {
                Id = Guid.NewGuid(),
                Folio = $"COT-HIST-{Guid.NewGuid():N}"[..28],
                OpticalCustomerId = customer.Id,
                OpticalCustomer = customer,
                PatientId = patient?.Id,
                Patient = patient,
                IssueDate = date,
                ValidUntilDate = date.AddDays(15),
                Status = QuotationStatus.ConvertedToOrder,
                CreatedAtUtc = now
            };
        }

        return new SalesOrder
        {
            Id = Guid.NewGuid(),
            Folio = $"PED-HIST-{Guid.NewGuid():N}"[..28],
            QuotationId = quotation?.Id,
            Quotation = quotation,
            Origin = includeQuotation
                ? OrderOrigin.Quotation
                : OrderOrigin.DirectSale,
            OpticalCustomerId = customer.Id,
            OpticalCustomer = customer,
            PatientId = patient?.Id,
            Patient = patient,
            OrderDate = date,
            Status = status,
            DiscountPercentApplied = 10m,
            CreditEnabledApplied = true,
            CreditDaysApplied = 30,
            CreditLimitApplied = 50000m,
            Subtotal = 100m,
            DiscountAmount = 10m,
            TaxAmount = 14.4m,
            Total = 104.4m,
            Notes = "Historial de prueba",
            CreatedAtUtc = now,
            ConfirmedAtUtc = status == SalesOrderStatus.Confirmed
                ? now
                : null,
            CancelledAtUtc = status == SalesOrderStatus.Cancelled
                ? now
                : null
        };
    }

    private async Task SaveAsync(
        OpticalCustomer customer,
        params SalesOrder[] orders)
    {
        await _factory.ExecuteDbContextAsync(async dbContext =>
        {
            dbContext.OpticalCustomers.Add(customer);
            dbContext.SalesOrders.AddRange(orders);
            await dbContext.SaveChangesAsync();
        });
    }

    private async Task<Quotation> SeedUnconvertedQuotationAsync()
    {
        var customer = TestData.CreateOpticalCustomer();
        var date = DateOnly.FromDateTime(DateTime.UtcNow);
        var quotation = new Quotation
        {
            Id = Guid.NewGuid(),
            Folio = $"COT-ONLY-{Guid.NewGuid():N}"[..28],
            OpticalCustomerId = customer.Id,
            OpticalCustomer = customer,
            IssueDate = date,
            ValidUntilDate = date.AddDays(15),
            Status = QuotationStatus.Accepted,
            CreatedAtUtc = DateTime.UtcNow
        };

        await _factory.ExecuteDbContextAsync(async dbContext =>
        {
            dbContext.OpticalCustomers.Add(customer);
            dbContext.Quotations.Add(quotation);
            await dbContext.SaveChangesAsync();
        });

        return quotation;
    }
}
