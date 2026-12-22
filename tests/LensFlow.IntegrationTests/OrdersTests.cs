using System.Net;
using System.Net.Http.Json;
using LensFlow.Api.Contracts.Orders;
using LensFlow.Application.Common.Authorization;
using LensFlow.Domain.Sales;
using LensFlow.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.IntegrationTests;

public sealed class OrdersTests
    : IClassFixture<LensFlowWebApplicationFactory>
{
    private readonly LensFlowWebApplicationFactory _factory;

    public OrdersTests(
        LensFlowWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetAll_RequiresPermission()
    {
        using var manageClient =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Orders.Manage);
        using var viewClient =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Orders.View);

        var forbidden = await manageClient.GetAsync(
            "/api/v1/orders");
        var allowed = await viewClient.GetAsync(
            "/api/v1/orders");

        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        Assert.NotNull(await allowed.Content
            .ReadFromJsonAsync<OrderResponse[]>());
    }

    [Fact]
    public async Task GetById_ReturnsOrder()
    {
        var order = await SeedOrderAsync(SalesOrderStatus.Draft);
        using var client =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Orders.View);

        var response = await client.GetAsync(
            $"/api/v1/orders/{order.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content
            .ReadFromJsonAsync<OrderResponse>();
        Assert.NotNull(result);
        Assert.Equal(order.Id, result.Id);
        Assert.Equal(order.Folio, result.Folio);
        Assert.Equal("Draft", result.Status);
        Assert.Equal(order.OpticalCustomerId, result.OpticalCustomerId);
    }

    [Fact]
    public async Task ConvertAcceptedQuotation_CreatesConfirmedOrder()
    {
        var quotation = await SeedQuotationAsync();
        using var client = await CreateManageClientAsync();

        var response = await ConvertAsync(client, quotation.Id);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await ReadOrderAsync(response);
        Assert.Equal("Quotation", order.Origin);
        Assert.Equal("Confirmed", order.Status);
        Assert.Equal(quotation.Id, order.QuotationId);
        Assert.StartsWith(
            $"PED-{DateTime.UtcNow:yyyyMMdd}-",
            order.Folio,
            StringComparison.Ordinal);
        Assert.NotNull(order.ConfirmedAtUtc);
        Assert.Equal(
            DateOnly.FromDateTime(DateTime.UtcNow),
            order.OrderDate);
    }

    [Fact]
    public async Task ConvertAcceptedQuotation_CopiesCustomerAndPatient()
    {
        var quotation = await SeedQuotationAsync(includePatient: true);
        using var client = await CreateManageClientAsync();

        var order = await ReadOrderAsync(
            await ConvertAsync(client, quotation.Id));

        Assert.Equal(
            quotation.OpticalCustomerId,
            order.OpticalCustomerId);
        Assert.Equal(
            quotation.OpticalCustomer.Code,
            order.OpticalCustomerCode);
        Assert.Equal(
            quotation.OpticalCustomer.TradeName,
            order.OpticalCustomerTradeName);
        Assert.Equal(quotation.PatientId, order.PatientId);
        Assert.Contains(
            quotation.Patient!.FirstName,
            order.PatientName,
            StringComparison.Ordinal);
        Assert.Contains(
            quotation.Patient.LastName,
            order.PatientName,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task ConvertAcceptedQuotation_CopiesCommercialSnapshot()
    {
        var quotation = await SeedQuotationAsync();
        using var client = await CreateManageClientAsync();

        var order = await ReadOrderAsync(
            await ConvertAsync(client, quotation.Id));

        Assert.Equal(
            quotation.DiscountPercentApplied,
            order.DiscountPercentApplied);
        Assert.Equal(
            quotation.CreditEnabledApplied,
            order.CreditEnabledApplied);
        Assert.Equal(
            quotation.CreditDaysApplied,
            order.CreditDaysApplied);
        Assert.Equal(
            quotation.CreditLimitApplied,
            order.CreditLimitApplied);
        Assert.Equal(quotation.Notes, order.Notes);
    }

    [Fact]
    public async Task ConvertAcceptedQuotation_CopiesTotalsExactly()
    {
        var quotation = await SeedQuotationAsync();
        using var client = await CreateManageClientAsync();

        var order = await ReadOrderAsync(
            await ConvertAsync(client, quotation.Id));

        Assert.Equal(quotation.Subtotal, order.Subtotal);
        Assert.Equal(quotation.DiscountAmount, order.DiscountAmount);
        Assert.Equal(quotation.TaxAmount, order.TaxAmount);
        Assert.Equal(quotation.Total, order.Total);
    }

    [Fact]
    public async Task ConvertAcceptedQuotation_CopiesAllItems()
    {
        var quotation = await SeedQuotationAsync(itemCount: 2);
        using var client = await CreateManageClientAsync();

        var order = await ReadOrderAsync(
            await ConvertAsync(client, quotation.Id));

        Assert.Equal(quotation.Items.Count, order.Items.Count);

        foreach (var source in quotation.Items)
        {
            var target = Assert.Single(
                order.Items,
                item => item.ItemCode == source.ItemCode);
            Assert.Equal(source.Description, target.Description);
            Assert.Equal(source.Quantity, target.Quantity);
            Assert.Equal(source.UnitPrice, target.UnitPrice);
            Assert.Equal(source.TaxRate, target.TaxRate);
            Assert.Equal(source.Subtotal, target.Subtotal);
            Assert.Equal(source.TaxAmount, target.TaxAmount);
            Assert.Equal(source.Total, target.Total);
        }
    }

    [Fact]
    public async Task ConvertAcceptedQuotation_PreservesProductId()
    {
        var quotation = await SeedQuotationAsync(
            includeProductId: true);
        var expectedProductId = quotation.Items.First().ProductId;
        using var client = await CreateManageClientAsync();

        var order = await ReadOrderAsync(
            await ConvertAsync(client, quotation.Id));

        Assert.NotNull(expectedProductId);
        Assert.Contains(
            order.Items,
            item => item.ProductId == expectedProductId);
    }

    [Fact]
    public async Task ConvertAcceptedQuotation_SetsQuotationConvertedToOrder()
    {
        var quotation = await SeedQuotationAsync();
        using var client = await CreateManageClientAsync();

        var response = await ConvertAsync(client, quotation.Id);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var storedStatus = await _factory.ExecuteDbContextAsync(
            dbContext => dbContext.Quotations
                .AsNoTracking()
                .Where(item => item.Id == quotation.Id)
                .Select(item => item.Status)
                .SingleAsync());

        Assert.Equal(
            QuotationStatus.ConvertedToOrder,
            storedStatus);
    }

    [Fact]
    public async Task ConvertAcceptedQuotation_CreatesAuditLog()
    {
        var quotation = await SeedQuotationAsync();
        using var client = await CreateManageClientAsync();

        var order = await ReadOrderAsync(
            await ConvertAsync(client, quotation.Id));

        var audits = await _factory.ExecuteDbContextAsync(
            dbContext => dbContext.AuditLogs
                .AsNoTracking()
                .Where(log =>
                    (log.EntityName == nameof(SalesOrder) &&
                        log.EntityId == order.Id.ToString()) ||
                    (log.EntityName == nameof(Quotation) &&
                        log.EntityId == quotation.Id.ToString()))
                .ToListAsync());

        Assert.Contains(
            audits,
            audit =>
                audit.EntityName == nameof(SalesOrder) &&
                audit.Action == "ADDED" &&
                audit.HttpMethod == "POST");
        Assert.Contains(
            audits,
            audit =>
                audit.EntityName == nameof(Quotation) &&
                audit.Action == "MODIFIED" &&
                audit.HttpMethod == "POST");
    }

    [Fact]
    public async Task ConvertNonAcceptedQuotation_ReturnsConflict()
    {
        var quotation = await SeedQuotationAsync(
            status: QuotationStatus.Sent);
        using var client = await CreateManageClientAsync();

        var response = await ConvertAsync(client, quotation.Id);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(
            "QUOTATION_NOT_ACCEPTED",
            await response.ReadErrorCodeAsync());
        Assert.False(await OrderExistsAsync(quotation.Id));
    }

    [Fact]
    public async Task ConvertAlreadyConvertedQuotation_ReturnsConflict()
    {
        var quotation = await SeedQuotationAsync();
        using var client = await CreateManageClientAsync();
        var first = await ConvertAsync(client, quotation.Id);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await ConvertAsync(client, quotation.Id);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal(
            "QUOTATION_ALREADY_CONVERTED",
            await second.ReadErrorCodeAsync());
        var count = await _factory.ExecuteDbContextAsync(
            dbContext => dbContext.SalesOrders.CountAsync(
                order => order.QuotationId == quotation.Id));
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task Conversion_IsTransactional()
    {
        var quotation = await SeedQuotationAsync();
        using var client = await CreateManageClientAsync();

        await _factory.ExecuteDbContextAsync(
            dbContext => dbContext.Database.ExecuteSqlRawAsync(
                """
                CREATE TRIGGER FailSalesOrderItem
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
                response = await ConvertAsync(client, quotation.Id);
            });

            Assert.True(
                exception is not null ||
                response is { IsSuccessStatusCode: false });
        }
        finally
        {
            await _factory.ExecuteDbContextAsync(
                dbContext => dbContext.Database.ExecuteSqlRawAsync(
                    "DROP TRIGGER IF EXISTS FailSalesOrderItem;"));
        }

        Assert.False(await OrderExistsAsync(quotation.Id));

        var storedStatus = await _factory.ExecuteDbContextAsync(
            dbContext => dbContext.Quotations
                .AsNoTracking()
                .Where(item => item.Id == quotation.Id)
                .Select(item => item.Status)
                .SingleAsync());
        Assert.Equal(QuotationStatus.Accepted, storedStatus);
    }

    [Fact]
    public async Task Status_DraftToConfirmed_Allowed()
    {
        var order = await SeedOrderAsync(SalesOrderStatus.Draft);
        using var client = await CreateManageClientAsync();

        var response = await client.PatchAsJsonAsync(
            $"/api/v1/orders/{order.Id}/status",
            new UpdateOrderStatusRequest("Confirmed"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await ReadOrderAsync(response);
        Assert.Equal("Confirmed", updated.Status);
        Assert.NotNull(updated.ConfirmedAtUtc);

        var auditExists = await _factory.ExecuteDbContextAsync(
            dbContext => dbContext.AuditLogs.AnyAsync(log =>
                log.EntityName == nameof(SalesOrder) &&
                log.EntityId == order.Id.ToString() &&
                log.Action == "MODIFIED" &&
                log.HttpMethod == "PATCH"));
        Assert.True(auditExists);
    }

    [Fact]
    public async Task Status_DraftToCancelled_Allowed()
    {
        var order = await SeedOrderAsync(SalesOrderStatus.Draft);
        using var client = await CreateManageClientAsync();

        var response = await client.PatchAsJsonAsync(
            $"/api/v1/orders/{order.Id}/status",
            new UpdateOrderStatusRequest("Cancelled"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await ReadOrderAsync(response);
        Assert.Equal("Cancelled", updated.Status);
        Assert.NotNull(updated.CancelledAtUtc);
    }

    [Fact]
    public async Task Status_ConfirmedToCancelled_Allowed()
    {
        var order = await SeedOrderAsync(SalesOrderStatus.Confirmed);
        using var client = await CreateManageClientAsync();

        var response = await client.PatchAsJsonAsync(
            $"/api/v1/orders/{order.Id}/status",
            new UpdateOrderStatusRequest("Cancelled"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await ReadOrderAsync(response);
        Assert.Equal("Cancelled", updated.Status);
        Assert.NotNull(updated.CancelledAtUtc);
    }

    [Fact]
    public async Task InvalidStatusTransition_ReturnsConflict()
    {
        var confirmed = await SeedOrderAsync(
            SalesOrderStatus.Confirmed);
        var cancelled = await SeedOrderAsync(
            SalesOrderStatus.Cancelled);
        using var client = await CreateManageClientAsync();

        var productionResponse = await client.PatchAsJsonAsync(
            $"/api/v1/orders/{confirmed.Id}/status",
            new UpdateOrderStatusRequest("InProduction"));
        var cancelledResponse = await client.PatchAsJsonAsync(
            $"/api/v1/orders/{cancelled.Id}/status",
            new UpdateOrderStatusRequest("Confirmed"));

        Assert.Equal(
            HttpStatusCode.Conflict,
            productionResponse.StatusCode);
        Assert.Equal(
            "INVALID_STATUS_TRANSITION",
            await productionResponse.ReadErrorCodeAsync());
        Assert.Equal(
            HttpStatusCode.Conflict,
            cancelledResponse.StatusCode);
    }

    [Fact]
    public async Task OrdersViewPermission_IsRequired()
    {
        using var anonymousClient = _factory.CreateAnonymousClient();
        using var unrelatedClient =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Quotations.View);

        var anonymousResponse = await anonymousClient.GetAsync(
            "/api/v1/orders");
        var unrelatedResponse = await unrelatedClient.GetAsync(
            "/api/v1/orders");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            anonymousResponse.StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            unrelatedResponse.StatusCode);
    }

    [Fact]
    public async Task OrdersManagePermission_IsRequired()
    {
        var quotation = await SeedQuotationAsync();
        var order = await SeedOrderAsync(SalesOrderStatus.Draft);
        using var viewClient =
            await _factory.CreateClientWithPermissionsAsync(
                Permissions.Orders.View);

        var convertResponse = await ConvertAsync(
            viewClient,
            quotation.Id);
        var statusResponse = await viewClient.PatchAsJsonAsync(
            $"/api/v1/orders/{order.Id}/status",
            new UpdateOrderStatusRequest("Confirmed"));

        Assert.Equal(
            HttpStatusCode.Forbidden,
            convertResponse.StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            statusResponse.StatusCode);
    }

    private Task<HttpClient> CreateManageClientAsync()
    {
        return _factory.CreateClientWithPermissionsAsync(
            Permissions.Orders.Manage);
    }

    private static Task<HttpResponseMessage> ConvertAsync(
        HttpClient client,
        Guid quotationId)
    {
        return client.PostAsync(
            $"/api/v1/orders/from-quotation/{quotationId}",
            null);
    }

    private static async Task<OrderResponse> ReadOrderAsync(
        HttpResponseMessage response)
    {
        var order = await response.Content
            .ReadFromJsonAsync<OrderResponse>();
        Assert.NotNull(order);
        return order;
    }

    private Task<bool> OrderExistsAsync(Guid quotationId)
    {
        return _factory.ExecuteDbContextAsync(
            dbContext => dbContext.SalesOrders
                .AnyAsync(order => order.QuotationId == quotationId));
    }

    private async Task<Quotation> SeedQuotationAsync(
        QuotationStatus status = QuotationStatus.Accepted,
        bool includePatient = true,
        bool includeProductId = false,
        int itemCount = 1)
    {
        var customer = TestData.CreateOpticalCustomer();
        var patient = includePatient
            ? TestData.CreatePatient(customer.Id)
            : null;
        var now = DateTime.UtcNow;
        var quotation = new Quotation
        {
            Id = Guid.NewGuid(),
            Folio = $"COT-TEST-{Guid.NewGuid():N}"[..24],
            OpticalCustomerId = customer.Id,
            OpticalCustomer = customer,
            PatientId = patient?.Id,
            Patient = patient,
            IssueDate = DateOnly.FromDateTime(now),
            ValidUntilDate = DateOnly.FromDateTime(now).AddDays(15),
            Status = status,
            DiscountPercentApplied = 12.34m,
            CreditEnabledApplied = true,
            CreditDaysApplied = 45,
            CreditLimitApplied = 98765.43m,
            Subtotal = 333.33m,
            DiscountAmount = 41.13m,
            TaxAmount = 46.75m,
            Total = 338.95m,
            Notes = "Snapshot histórico del pedido",
            CreatedAtUtc = now
        };

        for (var index = 0; index < itemCount; index++)
        {
            quotation.Items.Add(new QuotationItem
            {
                Id = Guid.NewGuid(),
                QuotationId = quotation.Id,
                Quotation = quotation,
                ProductId = includeProductId && index == 0
                    ? Guid.NewGuid()
                    : null,
                ItemCode = $"ITEM-{index + 1}",
                Description = $"Concepto histórico {index + 1}",
                Quantity = index + 1,
                UnitPrice = 111.11m + index,
                TaxRate = 16m,
                Subtotal = 111.11m + index,
                TaxAmount = 17.78m + index,
                Total = 128.89m + index
            });
        }

        await _factory.ExecuteDbContextAsync(async dbContext =>
        {
            dbContext.OpticalCustomers.Add(customer);

            if (patient is not null)
            {
                dbContext.Patients.Add(patient);
            }

            dbContext.Quotations.Add(quotation);
            await dbContext.SaveChangesAsync();
        });

        return quotation;
    }

    private async Task<SalesOrder> SeedOrderAsync(
        SalesOrderStatus status)
    {
        var customer = TestData.CreateOpticalCustomer();
        var now = DateTime.UtcNow;
        var order = new SalesOrder
        {
            Id = Guid.NewGuid(),
            Folio = $"PED-TEST-{Guid.NewGuid():N}"[..24],
            Origin = OrderOrigin.DirectSale,
            OpticalCustomerId = customer.Id,
            OpticalCustomer = customer,
            OrderDate = DateOnly.FromDateTime(now),
            Status = status,
            CreatedAtUtc = now,
            ConfirmedAtUtc = status == SalesOrderStatus.Confirmed
                ? now
                : null,
            CancelledAtUtc = status == SalesOrderStatus.Cancelled
                ? now
                : null
        };

        await _factory.ExecuteDbContextAsync(async dbContext =>
        {
            dbContext.OpticalCustomers.Add(customer);
            dbContext.SalesOrders.Add(order);
            await dbContext.SaveChangesAsync();
        });

        return order;
    }
}
