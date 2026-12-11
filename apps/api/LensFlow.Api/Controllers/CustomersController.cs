using System.Net.Mail;
using LensFlow.Api.Contracts.Customers;
using LensFlow.Application.Common.Authorization;
using LensFlow.Domain.Sales;
using LensFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.Api.Controllers;

[ApiController]
[Route("api/v1/customers")]
public sealed class CustomersController : ControllerBase
{
    private readonly LensFlowDbContext _dbContext;

    public CustomersController(
        LensFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [Authorize(Policy = Permissions.Customers.View)]
    public async Task<ActionResult<IEnumerable<CustomerResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var customers = await _dbContext.OpticalCustomers
            .AsNoTracking()
            .OrderBy(customer => customer.TradeName)
            .Select(customer => new CustomerResponse(
                customer.Id,
                customer.Code,
                customer.TradeName,
                customer.LegalName,
                customer.TaxId,
                customer.ContactName,
                customer.Phone,
                customer.Email,
                customer.Address,
                customer.City,
                customer.State,
                customer.PostalCode,
                customer.IsActive,
                customer.CreatedAtUtc,
                customer.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(customers);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.Customers.View)]
    public async Task<ActionResult<CustomerResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var customer = await _dbContext.OpticalCustomers
            .AsNoTracking()
            .FirstOrDefaultAsync(
                customer => customer.Id == id,
                cancellationToken);

        if (customer is null)
        {
            return NotFound(new
            {
                code = "CUSTOMER_NOT_FOUND",
                message = "The requested customer was not found."
            });
        }

        return Ok(ToResponse(customer));
    }

    [HttpPost]
    [Authorize(Policy = Permissions.Customers.Manage)]
    public async Task<ActionResult<CustomerResponse>> Create(
        CreateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var validationError = Validate(
            request.Code,
            request.TradeName,
            request.Email);

        if (validationError is not null)
        {
            return BadRequest(validationError);
        }

        var code =
            request.Code.Trim().ToUpperInvariant();

        var codeExists =
            await _dbContext.OpticalCustomers
                .AnyAsync(
                    customer =>
                        customer.Code == code,
                    cancellationToken);

        if (codeExists)
        {
            return Conflict(new
            {
                code = "CUSTOMER_CODE_ALREADY_EXISTS",
                message = "A customer with this code already exists."
            });
        }

        var customer = new OpticalCustomer
        {
            Id = Guid.NewGuid(),
            Code = code,
            TradeName = request.TradeName.Trim(),
            LegalName = Clean(request.LegalName),
            TaxId = CleanUpper(request.TaxId),
            ContactName = Clean(request.ContactName),
            Phone = Clean(request.Phone),
            Email = CleanLower(request.Email),
            Address = Clean(request.Address),
            City = Clean(request.City),
            State = Clean(request.State),
            PostalCode = Clean(request.PostalCode),
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        _dbContext.OpticalCustomers.Add(customer);

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return Created(
            $"/api/v1/customers/{customer.Id}",
            ToResponse(customer));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.Customers.Manage)]
    public async Task<ActionResult<CustomerResponse>> Update(
        Guid id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var validationError = Validate(
            request.Code,
            request.TradeName,
            request.Email);

        if (validationError is not null)
        {
            return BadRequest(validationError);
        }

        var customer =
            await _dbContext.OpticalCustomers
                .FirstOrDefaultAsync(
                    customer =>
                        customer.Id == id,
                    cancellationToken);

        if (customer is null)
        {
            return NotFound(new
            {
                code = "CUSTOMER_NOT_FOUND",
                message = "The requested customer was not found."
            });
        }

        var code =
            request.Code.Trim().ToUpperInvariant();

        var duplicateCode =
            await _dbContext.OpticalCustomers
                .AnyAsync(
                    other =>
                        other.Id != id &&
                        other.Code == code,
                    cancellationToken);

        if (duplicateCode)
        {
            return Conflict(new
            {
                code = "CUSTOMER_CODE_ALREADY_EXISTS",
                message = "A customer with this code already exists."
            });
        }

        customer.Code = code;
        customer.TradeName =
            request.TradeName.Trim();

        customer.LegalName =
            Clean(request.LegalName);

        customer.TaxId =
            CleanUpper(request.TaxId);

        customer.ContactName =
            Clean(request.ContactName);

        customer.Phone =
            Clean(request.Phone);

        customer.Email =
            CleanLower(request.Email);

        customer.Address =
            Clean(request.Address);

        customer.City =
            Clean(request.City);

        customer.State =
            Clean(request.State);

        customer.PostalCode =
            Clean(request.PostalCode);

        customer.UpdatedAtUtc =
            DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return Ok(ToResponse(customer));
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = Permissions.Customers.Manage)]
    public async Task<ActionResult<CustomerResponse>> UpdateStatus(
        Guid id,
        UpdateCustomerStatusRequest request,
        CancellationToken cancellationToken)
    {
        var customer =
            await _dbContext.OpticalCustomers
                .FirstOrDefaultAsync(
                    customer =>
                        customer.Id == id,
                    cancellationToken);

        if (customer is null)
        {
            return NotFound(new
            {
                code = "CUSTOMER_NOT_FOUND",
                message = "The requested customer was not found."
            });
        }

        customer.IsActive =
            request.IsActive;

        customer.UpdatedAtUtc =
            DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return Ok(ToResponse(customer));
    }

    private static CustomerResponse ToResponse(
        OpticalCustomer customer)
    {
        return new CustomerResponse(
            customer.Id,
            customer.Code,
            customer.TradeName,
            customer.LegalName,
            customer.TaxId,
            customer.ContactName,
            customer.Phone,
            customer.Email,
            customer.Address,
            customer.City,
            customer.State,
            customer.PostalCode,
            customer.IsActive,
            customer.CreatedAtUtc,
            customer.UpdatedAtUtc);
    }

    private static object? Validate(
        string? code,
        string? tradeName,
        string? email)
    {
        if (string.IsNullOrWhiteSpace(code) ||
            string.IsNullOrWhiteSpace(tradeName))
        {
            return new
            {
                code = "INVALID_REQUEST",
                message =
                    "Code and trade name are required."
            };
        }

        if (code.Trim().Length > 30)
        {
            return new
            {
                code = "INVALID_CODE",
                message =
                    "Code cannot exceed 30 characters."
            };
        }

        if (tradeName.Trim().Length > 150)
        {
            return new
            {
                code = "INVALID_TRADE_NAME",
                message =
                    "Trade name cannot exceed 150 characters."
            };
        }

        if (!string.IsNullOrWhiteSpace(email) &&
            !MailAddress.TryCreate(
                email.Trim(),
                out _))
        {
            return new
            {
                code = "INVALID_EMAIL",
                message =
                    "Email address is not valid."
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

    private static string? CleanUpper(
        string? value)
    {
        var clean = Clean(value);

        return clean?.ToUpperInvariant();
    }

    private static string? CleanLower(
        string? value)
    {
        var clean = Clean(value);

        return clean?.ToLowerInvariant();
    }
}