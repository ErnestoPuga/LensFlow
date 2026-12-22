using LensFlow.Api.Contracts.Orders;
using LensFlow.Application.Common.Authorization;
using LensFlow.Domain.Sales;
using LensFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.Api.Controllers;

[ApiController]
[Route("api/v1/orders")]
public sealed class OrdersController : ControllerBase
{
    private readonly LensFlowDbContext _dbContext;

    public OrdersController(
        LensFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [Authorize(Policy = Permissions.Orders.View)]
    public async Task<ActionResult<IEnumerable<OrderResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var orders = await _dbContext.SalesOrders
            .AsNoTracking()
            .Include(order => order.OpticalCustomer)
            .Include(order => order.Patient)
            .Include(order => order.Items)
            .OrderByDescending(order => order.OrderDate)
            .ThenByDescending(order => order.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return Ok(orders.Select(OrderResponseFactory.Create));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.Orders.View)]
    public async Task<ActionResult<OrderResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var order = await LoadOrderAsync(
            id,
            asNoTracking: true,
            cancellationToken);

        if (order is null)
        {
            return NotFound(new
            {
                code = "ORDER_NOT_FOUND",
                message = "The order was not found."
            });
        }

        return Ok(OrderResponseFactory.Create(order));
    }

    [HttpPost("from-quotation/{quotationId:guid}")]
    [Authorize(Policy = Permissions.Orders.Manage)]
    public async Task<ActionResult<OrderResponse>> FromQuotation(
        Guid quotationId,
        CancellationToken cancellationToken)
    {
        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        var quotation = await _dbContext.Quotations
            .Include(item => item.OpticalCustomer)
            .Include(item => item.Patient)
            .Include(item => item.Items)
            .FirstOrDefaultAsync(
                item => item.Id == quotationId,
                cancellationToken);

        if (quotation is null)
        {
            return NotFound(new
            {
                code = "QUOTATION_NOT_FOUND",
                message = "The quotation was not found."
            });
        }

        var alreadyConverted = await _dbContext.SalesOrders
            .AnyAsync(
                order => order.QuotationId == quotationId,
                cancellationToken);

        if (alreadyConverted)
        {
            return Conflict(new
            {
                code = "QUOTATION_ALREADY_CONVERTED",
                message = "The quotation was already converted to an order."
            });
        }

        if (quotation.Status != QuotationStatus.Accepted)
        {
            return Conflict(new
            {
                code = "QUOTATION_NOT_ACCEPTED",
                message = "Only accepted quotations can be converted to orders."
            });
        }

        var now = DateTime.UtcNow;
        var order = new SalesOrder
        {
            Id = Guid.NewGuid(),
            Folio = GenerateFolio(),
            QuotationId = quotation.Id,
            Quotation = quotation,
            Origin = OrderOrigin.Quotation,
            OpticalCustomerId = quotation.OpticalCustomerId,
            OpticalCustomer = quotation.OpticalCustomer,
            PatientId = quotation.PatientId,
            Patient = quotation.Patient,
            OrderDate = DateOnly.FromDateTime(now),
            Status = SalesOrderStatus.Confirmed,
            DiscountPercentApplied = quotation.DiscountPercentApplied,
            CreditEnabledApplied = quotation.CreditEnabledApplied,
            CreditDaysApplied = quotation.CreditDaysApplied,
            CreditLimitApplied = quotation.CreditLimitApplied,
            Subtotal = quotation.Subtotal,
            DiscountAmount = quotation.DiscountAmount,
            TaxAmount = quotation.TaxAmount,
            Total = quotation.Total,
            Notes = quotation.Notes,
            CreatedAtUtc = now,
            ConfirmedAtUtc = now
        };

        foreach (var quotationItem in quotation.Items)
        {
            order.Items.Add(new SalesOrderItem
            {
                Id = Guid.NewGuid(),
                SalesOrderId = order.Id,
                SalesOrder = order,
                ProductId = quotationItem.ProductId,
                ItemCode = quotationItem.ItemCode,
                Description = quotationItem.Description,
                Quantity = quotationItem.Quantity,
                UnitPrice = quotationItem.UnitPrice,
                TaxRate = quotationItem.TaxRate,
                Subtotal = quotationItem.Subtotal,
                TaxAmount = quotationItem.TaxAmount,
                Total = quotationItem.Total
            });
        }

        quotation.Status = QuotationStatus.ConvertedToOrder;
        quotation.UpdatedAtUtc = now;

        _dbContext.SalesOrders.Add(order);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        return Created(
            $"/api/v1/orders/{order.Id}",
            OrderResponseFactory.Create(order));
    }

    [HttpPost("direct-sale")]
    [Authorize(Policy = Permissions.Orders.Manage)]
    public async Task<ActionResult<OrderResponse>> CreateDirectSale(
        CreateDirectSaleRequest request,
        CancellationToken cancellationToken)
    {
        var validation = ValidateDirectSaleRequest(request);

        if (validation is not null)
        {
            return BadRequest(validation);
        }

        var customer = await _dbContext.OpticalCustomers
            .FirstOrDefaultAsync(
                item => item.Id == request.OpticalCustomerId,
                cancellationToken);

        if (customer is null)
        {
            return BadRequest(new
            {
                code = "CUSTOMER_NOT_FOUND",
                message = "The selected customer was not found."
            });
        }

        if (!customer.IsActive)
        {
            return BadRequest(new
            {
                code = "CUSTOMER_INACTIVE",
                message = "Direct sales cannot be created for an inactive customer."
            });
        }

        Patient? patient = null;

        if (request.PatientId.HasValue)
        {
            patient = await _dbContext.Patients
                .FirstOrDefaultAsync(
                    item => item.Id == request.PatientId.Value,
                    cancellationToken);

            if (patient is null)
            {
                return BadRequest(new
                {
                    code = "PATIENT_NOT_FOUND",
                    message = "The selected patient was not found."
                });
            }

            if (!patient.IsActive)
            {
                return BadRequest(new
                {
                    code = "PATIENT_INACTIVE",
                    message = "The selected patient is inactive."
                });
            }

            if (patient.OpticalCustomerId != customer.Id)
            {
                return BadRequest(new
                {
                    code = "PATIENT_CUSTOMER_MISMATCH",
                    message = "The patient does not belong to the selected customer."
                });
            }
        }

        var commercialCondition =
            await _dbContext.CommercialConditions
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    condition =>
                        condition.OpticalCustomerId == customer.Id &&
                        condition.IsActive,
                    cancellationToken);

        var now = DateTime.UtcNow;
        var order = new SalesOrder
        {
            Id = Guid.NewGuid(),
            Folio = GenerateFolio(),
            QuotationId = null,
            Origin = OrderOrigin.DirectSale,
            OpticalCustomerId = customer.Id,
            OpticalCustomer = customer,
            PatientId = patient?.Id,
            Patient = patient,
            OrderDate = request.OrderDate,
            Status = SalesOrderStatus.Confirmed,
            DiscountPercentApplied =
                commercialCondition?.DiscountPercent ?? 0m,
            CreditEnabledApplied =
                commercialCondition?.CreditEnabled ?? false,
            CreditDaysApplied =
                commercialCondition?.CreditDays ?? 0,
            CreditLimitApplied =
                commercialCondition?.CreditLimit ?? 0m,
            Notes = Clean(request.Notes),
            CreatedAtUtc = now,
            ConfirmedAtUtc = now
        };

        try
        {
            await AddDirectSaleItemsAsync(
                order,
                request.Items,
                cancellationToken);
        }
        catch (InvalidOperationException exception)
            when (exception.Message == "CATALOG_ITEM_NOT_FOUND")
        {
            return BadRequest(new
            {
                code = "CATALOG_ITEM_NOT_FOUND",
                message = "The selected catalog item does not exist or is inactive."
            });
        }

        QuotationCalculator.Recalculate(order);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        _dbContext.SalesOrders.Add(order);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        return Created(
            $"/api/v1/orders/{order.Id}",
            OrderResponseFactory.Create(order));
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = Permissions.Orders.Manage)]
    public async Task<ActionResult<OrderResponse>> UpdateStatus(
        Guid id,
        UpdateOrderStatusRequest request,
        CancellationToken cancellationToken)
    {
        var order = await LoadOrderAsync(
            id,
            asNoTracking: false,
            cancellationToken);

        if (order is null)
        {
            return NotFound(new
            {
                code = "ORDER_NOT_FOUND",
                message = "The order was not found."
            });
        }

        if (!Enum.TryParse<SalesOrderStatus>(
            request.Status,
            true,
            out var newStatus))
        {
            return BadRequest(new
            {
                code = "INVALID_ORDER_STATUS"
            });
        }

        if (!IsValidTransition(order.Status, newStatus))
        {
            return Conflict(new
            {
                code = "INVALID_STATUS_TRANSITION",
                message =
                    $"Cannot change order from {order.Status} to {newStatus}."
            });
        }

        var now = DateTime.UtcNow;

        order.Status = newStatus;
        order.UpdatedAtUtc = now;

        if (newStatus == SalesOrderStatus.Confirmed)
        {
            order.ConfirmedAtUtc = now;
        }

        if (newStatus == SalesOrderStatus.Cancelled)
        {
            order.CancelledAtUtc = now;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(OrderResponseFactory.Create(order));
    }

    private async Task<SalesOrder?> LoadOrderAsync(
        Guid id,
        bool asNoTracking,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.SalesOrders
            .Include(order => order.OpticalCustomer)
            .Include(order => order.Patient)
            .Include(order => order.Items)
            .AsQueryable();

        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(
            order => order.Id == id,
            cancellationToken);
    }

    private async Task AddDirectSaleItemsAsync(
        SalesOrder order,
        IEnumerable<CreateDirectSaleItemRequest> requests,
        CancellationToken cancellationToken)
    {
        foreach (var request in requests)
        {
            if (request.ProductId.HasValue)
            {
                var catalogItem = await _dbContext.SalesCatalogItems
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        item =>
                            item.Id == request.ProductId.Value &&
                            item.IsActive,
                        cancellationToken);

                if (catalogItem is null)
                {
                    throw new InvalidOperationException(
                        "CATALOG_ITEM_NOT_FOUND");
                }

                order.Items.Add(new SalesOrderItem
                {
                    Id = Guid.NewGuid(),
                    SalesOrderId = order.Id,
                    SalesOrder = order,
                    ProductId = catalogItem.Id,
                    ItemCode = SalesCatalogItemFormatter.BuildCode(
                        catalogItem),
                    Description =
                        SalesCatalogItemFormatter.BuildDescription(
                            catalogItem),
                    Quantity = request.Quantity,
                    UnitPrice = catalogItem.SalePriceBeforeTax,
                    TaxRate = catalogItem.TaxRatePercent
                });

                continue;
            }

            order.Items.Add(new SalesOrderItem
            {
                Id = Guid.NewGuid(),
                SalesOrderId = order.Id,
                SalesOrder = order,
                ProductId = null,
                ItemCode = Clean(request.ItemCode),
                Description = request.Description.Trim(),
                Quantity = request.Quantity,
                UnitPrice = request.UnitPrice,
                TaxRate = request.TaxRate
            });
        }
    }

    private static object? ValidateDirectSaleRequest(
        CreateDirectSaleRequest request)
    {
        if (request.Items is null || request.Items.Count == 0)
        {
            return new
            {
                code = "ORDER_ITEMS_REQUIRED",
                message = "At least one order item is required."
            };
        }

        foreach (var item in request.Items)
        {
            if (item.Quantity <= 0m)
            {
                return new
                {
                    code = "INVALID_ITEM_QUANTITY",
                    message = "Item quantity must be greater than zero."
                };
            }

            if (!item.ProductId.HasValue)
            {
                if (string.IsNullOrWhiteSpace(item.Description))
                {
                    return new
                    {
                        code = "ITEM_DESCRIPTION_REQUIRED",
                        message = "Description is required for manual items."
                    };
                }

                if (item.Description.Trim().Length > 300)
                {
                    return new { code = "ITEM_DESCRIPTION_TOO_LONG" };
                }

                if (item.ItemCode?.Trim().Length > 50)
                {
                    return new { code = "ITEM_CODE_TOO_LONG" };
                }

                if (item.UnitPrice < 0m)
                {
                    return new
                    {
                        code = "INVALID_ITEM_PRICE",
                        message = "Unit price cannot be negative."
                    };
                }

                if (item.TaxRate < 0m || item.TaxRate > 100m)
                {
                    return new
                    {
                        code = "INVALID_ITEM_TAX_RATE",
                        message = "Tax rate must be between 0 and 100."
                    };
                }
            }
        }

        if (request.Notes?.Trim().Length > 1000)
        {
            return new { code = "INVALID_NOTES" };
        }

        return null;
    }

    private static bool IsValidTransition(
        SalesOrderStatus current,
        SalesOrderStatus next)
    {
        return current switch
        {
            SalesOrderStatus.Draft =>
                next is SalesOrderStatus.Confirmed or
                    SalesOrderStatus.Cancelled,

            SalesOrderStatus.Confirmed =>
                next == SalesOrderStatus.Cancelled,

            _ => false
        };
    }

    private static string GenerateFolio()
    {
        return
            $"PED-{DateTime.UtcNow:yyyyMMdd}-" +
            Guid.NewGuid()
                .ToString("N")[..6]
                .ToUpperInvariant();
    }

    private static string? Clean(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

}
