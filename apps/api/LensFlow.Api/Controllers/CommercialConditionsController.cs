using LensFlow.Api.Contracts.CommercialConditions;
using LensFlow.Application.Common.Authorization;
using LensFlow.Domain.Sales;
using LensFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.Api.Controllers;

[ApiController]
[Route("api/v1/commercial-conditions")]
public sealed class CommercialConditionsController
    : ControllerBase
{
    private readonly LensFlowDbContext _dbContext;

    public CommercialConditionsController(
        LensFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [Authorize(
        Policy = Permissions.CommercialConditions.View)]
    public async Task<ActionResult<
        IEnumerable<CommercialConditionResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var conditions =
            await _dbContext.CommercialConditions
                .AsNoTracking()
                .OrderBy(condition =>
                    condition.OpticalCustomer.TradeName)
                .Select(condition =>
                    new CommercialConditionResponse(
                        condition.Id,
                        condition.OpticalCustomerId,
                        condition.OpticalCustomer.Code,
                        condition.OpticalCustomer.TradeName,
                        condition.DiscountPercent,
                        condition.CreditEnabled,
                        condition.CreditDays,
                        condition.CreditLimit,
                        condition.Notes,
                        condition.IsActive,
                        condition.CreatedAtUtc,
                        condition.UpdatedAtUtc))
                .ToListAsync(cancellationToken);

        return Ok(conditions);
    }

    [HttpGet("{id:guid}")]
    [Authorize(
        Policy = Permissions.CommercialConditions.View)]
    public async Task<ActionResult<
        CommercialConditionResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var condition =
            await _dbContext.CommercialConditions
                .AsNoTracking()
                .Include(condition =>
                    condition.OpticalCustomer)
                .FirstOrDefaultAsync(
                    condition =>
                        condition.Id == id,
                    cancellationToken);

        if (condition is null)
        {
            return NotFound(new
            {
                code =
                    "COMMERCIAL_CONDITION_NOT_FOUND",
                message =
                    "The commercial condition was not found."
            });
        }

        return Ok(ToResponse(condition));
    }

    [HttpGet("by-customer/{customerId:guid}")]
    [Authorize(
        Policy = Permissions.CommercialConditions.View)]
    public async Task<ActionResult<
        CommercialConditionResponse>> GetByCustomer(
        Guid customerId,
        CancellationToken cancellationToken)
    {
        var condition =
            await _dbContext.CommercialConditions
                .AsNoTracking()
                .Include(condition =>
                    condition.OpticalCustomer)
                .FirstOrDefaultAsync(
                    condition =>
                        condition.OpticalCustomerId ==
                        customerId,
                    cancellationToken);

        if (condition is null)
        {
            return NotFound(new
            {
                code =
                    "COMMERCIAL_CONDITION_NOT_FOUND",
                message =
                    "The customer has no commercial condition."
            });
        }

        return Ok(ToResponse(condition));
    }

    [HttpPost]
    [Authorize(
        Policy = Permissions.CommercialConditions.Manage)]
    public async Task<ActionResult<
        CommercialConditionResponse>> Create(
        CreateCommercialConditionRequest request,
        CancellationToken cancellationToken)
    {
        var validationError = Validate(
            request.DiscountPercent,
            request.CreditEnabled,
            request.CreditDays,
            request.CreditLimit,
            request.Notes);

        if (validationError is not null)
        {
            return BadRequest(validationError);
        }

        var customer =
            await _dbContext.OpticalCustomers
                .FirstOrDefaultAsync(
                    customer =>
                        customer.Id ==
                        request.OpticalCustomerId,
                    cancellationToken);

        if (customer is null)
        {
            return BadRequest(new
            {
                code = "CUSTOMER_NOT_FOUND",
                message =
                    "The selected customer was not found."
            });
        }

        if (!customer.IsActive)
        {
            return BadRequest(new
            {
                code = "CUSTOMER_INACTIVE",
                message =
                    "Commercial conditions cannot be created for an inactive customer."
            });
        }

        var alreadyExists =
            await _dbContext.CommercialConditions
                .AnyAsync(
                    condition =>
                        condition.OpticalCustomerId ==
                        customer.Id,
                    cancellationToken);

        if (alreadyExists)
        {
            return Conflict(new
            {
                code =
                    "COMMERCIAL_CONDITION_ALREADY_EXISTS",
                message =
                    "The customer already has commercial conditions."
            });
        }

        var condition =
            new CommercialCondition
            {
                Id = Guid.NewGuid(),

                OpticalCustomerId =
                    customer.Id,

                OpticalCustomer =
                    customer,

                DiscountPercent =
                    request.DiscountPercent,

                CreditEnabled =
                    request.CreditEnabled,

                CreditDays =
                    request.CreditEnabled
                        ? request.CreditDays
                        : 0,

                CreditLimit =
                    request.CreditEnabled
                        ? request.CreditLimit
                        : 0m,

                Notes =
                    Clean(request.Notes),

                IsActive = true,

                CreatedAtUtc =
                    DateTime.UtcNow
            };

        _dbContext.CommercialConditions.Add(
            condition);

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return Created(
            $"/api/v1/commercial-conditions/{condition.Id}",
            ToResponse(condition));
    }

    [HttpPut("{id:guid}")]
    [Authorize(
        Policy = Permissions.CommercialConditions.Manage)]
    public async Task<ActionResult<
        CommercialConditionResponse>> Update(
        Guid id,
        UpdateCommercialConditionRequest request,
        CancellationToken cancellationToken)
    {
        var validationError = Validate(
            request.DiscountPercent,
            request.CreditEnabled,
            request.CreditDays,
            request.CreditLimit,
            request.Notes);

        if (validationError is not null)
        {
            return BadRequest(validationError);
        }

        var condition =
            await _dbContext.CommercialConditions
                .Include(condition =>
                    condition.OpticalCustomer)
                .FirstOrDefaultAsync(
                    condition =>
                        condition.Id == id,
                    cancellationToken);

        if (condition is null)
        {
            return NotFound(new
            {
                code =
                    "COMMERCIAL_CONDITION_NOT_FOUND",
                message =
                    "The commercial condition was not found."
            });
        }

        condition.DiscountPercent =
            request.DiscountPercent;

        condition.CreditEnabled =
            request.CreditEnabled;

        condition.CreditDays =
            request.CreditEnabled
                ? request.CreditDays
                : 0;

        condition.CreditLimit =
            request.CreditEnabled
                ? request.CreditLimit
                : 0m;

        condition.Notes =
            Clean(request.Notes);

        condition.UpdatedAtUtc =
            DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return Ok(ToResponse(condition));
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(
        Policy = Permissions.CommercialConditions.Manage)]
    public async Task<ActionResult<
        CommercialConditionResponse>> UpdateStatus(
        Guid id,
        UpdateCommercialConditionStatusRequest request,
        CancellationToken cancellationToken)
    {
        var condition =
            await _dbContext.CommercialConditions
                .Include(condition =>
                    condition.OpticalCustomer)
                .FirstOrDefaultAsync(
                    condition =>
                        condition.Id == id,
                    cancellationToken);

        if (condition is null)
        {
            return NotFound(new
            {
                code =
                    "COMMERCIAL_CONDITION_NOT_FOUND",
                message =
                    "The commercial condition was not found."
            });
        }

        condition.IsActive =
            request.IsActive;

        condition.UpdatedAtUtc =
            DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return Ok(ToResponse(condition));
    }

    private static CommercialConditionResponse
        ToResponse(
            CommercialCondition condition)
    {
        return new CommercialConditionResponse(
            condition.Id,
            condition.OpticalCustomerId,
            condition.OpticalCustomer.Code,
            condition.OpticalCustomer.TradeName,
            condition.DiscountPercent,
            condition.CreditEnabled,
            condition.CreditDays,
            condition.CreditLimit,
            condition.Notes,
            condition.IsActive,
            condition.CreatedAtUtc,
            condition.UpdatedAtUtc);
    }

    private static object? Validate(
        decimal discountPercent,
        bool creditEnabled,
        int creditDays,
        decimal creditLimit,
        string? notes)
    {
        if (
            discountPercent < 0m ||
            discountPercent > 100m)
        {
            return new
            {
                code =
                    "INVALID_DISCOUNT_PERCENT",
                message =
                    "Discount must be between 0 and 100 percent."
            };
        }

        if (creditEnabled)
        {
            if (
                creditDays < 1 ||
                creditDays > 365)
            {
                return new
                {
                    code =
                        "INVALID_CREDIT_DAYS",
                    message =
                        "Credit days must be between 1 and 365."
                };
            }

            if (creditLimit <= 0m)
            {
                return new
                {
                    code =
                        "INVALID_CREDIT_LIMIT",
                    message =
                        "Credit limit must be greater than zero."
                };
            }
        }

        if (
            notes is not null &&
            notes.Trim().Length > 1000)
        {
            return new
            {
                code = "INVALID_NOTES",
                message =
                    "Notes cannot exceed 1000 characters."
            };
        }

        return null;
    }

    private static string? Clean(
        string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }
}