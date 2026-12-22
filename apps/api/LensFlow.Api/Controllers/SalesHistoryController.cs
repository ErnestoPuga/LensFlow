using LensFlow.Api.Contracts.Orders;
using LensFlow.Api.Contracts.SalesHistory;
using LensFlow.Application.Common.Authorization;
using LensFlow.Domain.Sales;
using LensFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.Api.Controllers;

[ApiController]
[Route("api/v1/sales-history")]
[Authorize(Policy = Permissions.SalesHistory.View)]
public sealed class SalesHistoryController : ControllerBase
{
    private readonly LensFlowDbContext _dbContext;

    public SalesHistoryController(
        LensFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<
        IReadOnlyCollection<SalesHistoryEntryResponse>>> GetAll(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] Guid? customerId,
        [FromQuery] Guid? patientId,
        [FromQuery] string? origin,
        [FromQuery] string? status,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        if (from.HasValue && to.HasValue && from.Value > to.Value)
        {
            return BadRequest(new
            {
                code = "INVALID_DATE_RANGE",
                message = "The start date cannot be after the end date."
            });
        }

        OrderOrigin? parsedOrigin = null;

        if (!string.IsNullOrWhiteSpace(origin))
        {
            if (!Enum.TryParse<OrderOrigin>(
                    origin.Trim(),
                    true,
                    out var value) ||
                !Enum.IsDefined(value))
            {
                return BadRequest(new
                {
                    code = "INVALID_ORDER_ORIGIN",
                    message = "The order origin is invalid."
                });
            }

            parsedOrigin = value;
        }

        SalesOrderStatus? parsedStatus = null;

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<SalesOrderStatus>(
                    status.Trim(),
                    true,
                    out var value) ||
                !Enum.IsDefined(value))
            {
                return BadRequest(new
                {
                    code = "INVALID_ORDER_STATUS",
                    message = "The order status is invalid."
                });
            }

            parsedStatus = value;
        }

        var query = _dbContext.SalesOrders
            .AsNoTracking()
            .AsQueryable();

        if (from.HasValue)
        {
            query = query.Where(order => order.OrderDate >= from.Value);
        }

        if (to.HasValue)
        {
            query = query.Where(order => order.OrderDate <= to.Value);
        }

        if (customerId.HasValue)
        {
            query = query.Where(order =>
                order.OpticalCustomerId == customerId.Value);
        }

        if (patientId.HasValue)
        {
            query = query.Where(order => order.PatientId == patientId.Value);
        }

        if (parsedOrigin.HasValue)
        {
            query = query.Where(order => order.Origin == parsedOrigin.Value);
        }

        if (parsedStatus.HasValue)
        {
            query = query.Where(order => order.Status == parsedStatus.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";

            query = query.Where(order =>
                EF.Functions.Like(order.Folio, pattern) ||
                (order.Quotation != null &&
                    EF.Functions.Like(order.Quotation.Folio, pattern)) ||
                EF.Functions.Like(order.OpticalCustomer.Code, pattern) ||
                EF.Functions.Like(
                    order.OpticalCustomer.TradeName,
                    pattern) ||
                (order.Patient != null &&
                    (EF.Functions.Like(order.Patient.FirstName, pattern) ||
                     EF.Functions.Like(order.Patient.LastName, pattern) ||
                     (order.Patient.SecondLastName != null &&
                      EF.Functions.Like(
                          order.Patient.SecondLastName,
                          pattern)) ||
                     EF.Functions.Like(
                         order.Patient.FirstName + " " +
                         order.Patient.LastName + " " +
                         (order.Patient.SecondLastName ?? string.Empty),
                         pattern))));
        }

        var entries = await query
            .OrderByDescending(order => order.OrderDate)
            .ThenByDescending(order => order.CreatedAtUtc)
            .Select(order => new SalesHistoryEntryResponse(
                order.Id,
                order.Folio,
                order.OrderDate,
                order.Origin.ToString(),
                order.Status.ToString(),
                order.OpticalCustomerId,
                order.OpticalCustomer.Code,
                order.OpticalCustomer.TradeName,
                order.PatientId,
                order.Patient == null
                    ? null
                    : order.Patient.FirstName + " " +
                      order.Patient.LastName +
                      (order.Patient.SecondLastName == null
                          ? string.Empty
                          : " " + order.Patient.SecondLastName),
                order.QuotationId,
                order.Quotation == null
                    ? null
                    : order.Quotation.Folio,
                order.Subtotal,
                order.DiscountAmount,
                order.TaxAmount,
                order.Total,
                order.CreditEnabledApplied,
                order.CreditDaysApplied,
                order.CreatedAtUtc,
                order.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(entries);
    }

    [HttpGet("{orderId:guid}")]
    public async Task<ActionResult<OrderResponse>> GetById(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        var order = await _dbContext.SalesOrders
            .AsNoTracking()
            .Include(item => item.OpticalCustomer)
            .Include(item => item.Patient)
            .Include(item => item.Items)
            .FirstOrDefaultAsync(
                item => item.Id == orderId,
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
}
