using LensFlow.Api.Contracts.Quotations;
using LensFlow.Application.Common.Authorization;
using LensFlow.Domain.Sales;
using LensFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.Api.Controllers;

[ApiController]
[Route("api/v1/quotations")]
public sealed class QuotationsController : ControllerBase
{
    private readonly LensFlowDbContext _dbContext;

    public QuotationsController(
        LensFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [Authorize(Policy = Permissions.Quotations.View)]
    public async Task<ActionResult<
        IEnumerable<QuotationResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var quotations =
            await _dbContext.Quotations
                .AsNoTracking()
                .Include(q => q.OpticalCustomer)
                .Include(q => q.Patient)
                .Include(q => q.Items)
                .OrderByDescending(q => q.IssueDate)
                .ThenByDescending(q => q.CreatedAtUtc)
                .ToListAsync(cancellationToken);

        return Ok(
            quotations.Select(ToResponse));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.Quotations.View)]
    public async Task<ActionResult<QuotationResponse>>
        GetById(
            Guid id,
            CancellationToken cancellationToken)
    {
        var quotation =
            await LoadQuotationAsync(
                id,
                cancellationToken);

        if (quotation is null)
        {
            return NotFound(new
            {
                code = "QUOTATION_NOT_FOUND",
                message =
                    "The quotation was not found."
            });
        }

        return Ok(ToResponse(quotation));
    }

    [HttpPost]
    [Authorize(Policy = Permissions.Quotations.Manage)]
    public async Task<ActionResult<QuotationResponse>>
        Create(
            CreateQuotationRequest request,
            CancellationToken cancellationToken)
    {
        var validation =
            ValidateRequest(
                request.IssueDate,
                request.ValidUntilDate,
                request.Notes,
                request.Items);

        if (validation is not null)
        {
            return BadRequest(validation);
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
                    "Quotations cannot be created for an inactive customer."
            });
        }

        Patient? patient = null;

        if (request.PatientId.HasValue)
        {
            patient =
                await _dbContext.Patients
                    .FirstOrDefaultAsync(
                        patient =>
                            patient.Id ==
                            request.PatientId.Value,
                        cancellationToken);

            if (patient is null)
            {
                return BadRequest(new
                {
                    code = "PATIENT_NOT_FOUND",
                    message =
                        "The selected patient was not found."
                });
            }

            if (!patient.IsActive)
            {
                return BadRequest(new
                {
                    code = "PATIENT_INACTIVE",
                    message =
                        "The selected patient is inactive."
                });
            }

            if (
                patient.OpticalCustomerId !=
                customer.Id)
            {
                return BadRequest(new
                {
                    code =
                        "PATIENT_CUSTOMER_MISMATCH",
                    message =
                        "The patient does not belong to the selected customer."
                });
            }
        }

        var commercialCondition =
            await _dbContext.CommercialConditions
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    condition =>
                        condition.OpticalCustomerId ==
                            customer.Id &&
                        condition.IsActive,
                    cancellationToken);

        var quotation = new Quotation
        {
            Id = Guid.NewGuid(),

            Folio =
                GenerateFolio(),

            OpticalCustomerId =
                customer.Id,

            OpticalCustomer =
                customer,

            PatientId =
                patient?.Id,

            Patient =
                patient,

            IssueDate =
                request.IssueDate,

            ValidUntilDate =
                request.ValidUntilDate,

            Status =
                QuotationStatus.Draft,

            DiscountPercentApplied =
                commercialCondition
                    ?.DiscountPercent ?? 0m,

            CreditEnabledApplied =
                commercialCondition
                    ?.CreditEnabled ?? false,

            CreditDaysApplied =
                commercialCondition
                    ?.CreditDays ?? 0,

            CreditLimitApplied =
                commercialCondition
                    ?.CreditLimit ?? 0m,

            Notes =
                Clean(request.Notes),

            CreatedAtUtc =
                DateTime.UtcNow
        };

        try
        {
            await AddItemsAsync(
                quotation,
                request.Items,
                cancellationToken);
        }
        catch (InvalidOperationException ex)
            when (
                ex.Message ==
                "CATALOG_ITEM_NOT_FOUND")
        {
            return BadRequest(new
            {
                code =
                    "CATALOG_ITEM_NOT_FOUND",

                message =
                    "The selected catalog item does not exist or is inactive."
            });
        }

        QuotationCalculator.Recalculate(
            quotation);

        _dbContext.Quotations.Add(
            quotation);

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return Created(
            $"/api/v1/quotations/{quotation.Id}",
            ToResponse(quotation));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.Quotations.Manage)]
    public async Task<ActionResult<QuotationResponse>>
        Update(
            Guid id,
            UpdateQuotationRequest request,
            CancellationToken cancellationToken)
    {
        var validation =
            ValidateRequest(
                request.IssueDate,
                request.ValidUntilDate,
                request.Notes,
                request.Items);

        if (validation is not null)
        {
            return BadRequest(validation);
        }

        var quotation =
            await LoadQuotationForUpdateAsync(
                id,
                cancellationToken);

        if (quotation is null)
        {
            return NotFound(new
            {
                code = "QUOTATION_NOT_FOUND",
                message =
                    "The quotation was not found."
            });
        }

        if (
            quotation.Status !=
            QuotationStatus.Draft)
        {
            return Conflict(new
            {
                code =
                    "QUOTATION_NOT_EDITABLE",
                message =
                    "Only draft quotations can be edited."
            });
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
                code = "CUSTOMER_NOT_FOUND"
            });
        }

        if (!customer.IsActive)
        {
            return BadRequest(new
            {
                code = "CUSTOMER_INACTIVE"
            });
        }

        Patient? patient = null;

        if (request.PatientId.HasValue)
        {
            patient =
                await _dbContext.Patients
                    .FirstOrDefaultAsync(
                        patient =>
                            patient.Id ==
                            request.PatientId.Value,
                        cancellationToken);

            if (patient is null)
            {
                return BadRequest(new
                {
                    code = "PATIENT_NOT_FOUND"
                });
            }

            if (!patient.IsActive)
            {
                return BadRequest(new
                {
                    code = "PATIENT_INACTIVE"
                });
            }

            if (
                patient.OpticalCustomerId !=
                customer.Id)
            {
                return BadRequest(new
                {
                    code =
                        "PATIENT_CUSTOMER_MISMATCH"
                });
            }
        }

        var customerChanged =
            quotation.OpticalCustomerId !=
            customer.Id;

        CommercialCondition?
            commercialCondition = null;

        if (customerChanged)
        {
            commercialCondition =
                await _dbContext
                    .CommercialConditions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        condition =>
                            condition.OpticalCustomerId ==
                                customer.Id &&
                            condition.IsActive,
                        cancellationToken);
        }

        await using var transaction =
            await _dbContext.Database
                .BeginTransactionAsync(
                    cancellationToken);

        try
        {
            //
            // Los conceptos anteriores NO están
            // cargados en el ChangeTracker.
            //
            // Los eliminamos directamente por FK.
            //
            await _dbContext.QuotationItems
                .Where(item =>
                    item.QuotationId ==
                    quotation.Id)
                .ExecuteDeleteAsync(
                    cancellationToken);

            quotation.OpticalCustomerId =
                customer.Id;

            quotation.OpticalCustomer =
                customer;

            quotation.PatientId =
                patient?.Id;

            quotation.Patient =
                patient;

            quotation.IssueDate =
                request.IssueDate;

            quotation.ValidUntilDate =
                request.ValidUntilDate;

            quotation.Notes =
                Clean(request.Notes);

            quotation.UpdatedAtUtc =
                DateTime.UtcNow;

            if (customerChanged)
            {
                quotation.DiscountPercentApplied =
                    commercialCondition
                        ?.DiscountPercent ?? 0m;

                quotation.CreditEnabledApplied =
                    commercialCondition
                        ?.CreditEnabled ?? false;

                quotation.CreditDaysApplied =
                    commercialCondition
                        ?.CreditDays ?? 0;

                quotation.CreditLimitApplied =
                    commercialCondition
                        ?.CreditLimit ?? 0m;
            }

            //
            // Como Items NO fue Include(),
            // la colección está limpia.
            //
            try
            {
                await AddItemsAsync(
                    quotation,
                    request.Items,
                    cancellationToken);
            }
            catch (InvalidOperationException ex)
                when (
                    ex.Message ==
                    "CATALOG_ITEM_NOT_FOUND")
            {
                await transaction.RollbackAsync(
                    cancellationToken);

                return BadRequest(new
                {
                    code =
                        "CATALOG_ITEM_NOT_FOUND",

                    message =
                        "The selected catalog item does not exist or is inactive."
                });
            }

            // IMPORTANTE:
            // son conceptos nuevos y deben insertarse.
            foreach (var item in quotation.Items)
            {
                _dbContext.Entry(item).State =
                    EntityState.Added;
            }

            QuotationCalculator.Recalculate(
                quotation);

            await _dbContext
                .SaveChangesAsync(
                    cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            return Ok(
                ToResponse(quotation));
        }
        catch (DbUpdateConcurrencyException ex)
        {
            var details =
                string.Join(
                    " | ",
                    ex.Entries.Select(entry =>
                    {
                        var primaryKey =
                            entry.Metadata.FindPrimaryKey();

                        var keyValues =
                            primaryKey is null
                                ? "NO_KEY"
                                : string.Join(
                                    ", ",
                                    primaryKey.Properties.Select(
                                        property =>
                                            $"{property.Name}=" +
                                            $"{entry.Property(property.Name).CurrentValue}"));

                        return
                            $"Entity={entry.Metadata.ClrType.Name}; " +
                            $"State={entry.State}; " +
                            $"Key=[{keyValues}]";
                    }));

            await transaction.RollbackAsync(
                cancellationToken);

            throw new InvalidOperationException(
                $"QUOTATION_UPDATE_CONCURRENCY: {details}",
                ex);
        }
        catch
        {
            await transaction.RollbackAsync(
                cancellationToken);

            throw;
        }
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = Permissions.Quotations.Manage)]
    public async Task<ActionResult<QuotationResponse>>
        UpdateStatus(
            Guid id,
            UpdateQuotationStatusRequest request,
            CancellationToken cancellationToken)
    {
        var quotation =
            await LoadQuotationAsync(
                id,
                cancellationToken);

        if (quotation is null)
        {
            return NotFound(new
            {
                code = "QUOTATION_NOT_FOUND"
            });
        }

        if (
            !Enum.TryParse<QuotationStatus>(
                request.Status,
                true,
                out var newStatus))
        {
            return BadRequest(new
            {
                code =
                    "INVALID_QUOTATION_STATUS"
            });
        }

        if (
            newStatus ==
            QuotationStatus.ConvertedToOrder)
        {
            return Conflict(new
            {
                code =
                    "ORDER_CONVERSION_REQUIRED",
                message =
                    "ConvertedToOrder is assigned when an order is created."
            });
        }

        if (
            !IsValidTransition(
                quotation.Status,
                newStatus))
        {
            return Conflict(new
            {
                code =
                    "INVALID_STATUS_TRANSITION",
                message =
                    $"Cannot change quotation from {quotation.Status} to {newStatus}."
            });
        }

        quotation.Status =
            newStatus;

        quotation.UpdatedAtUtc =
            DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return Ok(
            ToResponse(quotation));
    }

    private async Task<Quotation?>
        LoadQuotationAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        return await _dbContext.Quotations
            .Include(q => q.OpticalCustomer)
            .Include(q => q.Patient)
            .Include(q => q.Items)
            .FirstOrDefaultAsync(
                q => q.Id == id,
                cancellationToken);
    }

    private async Task<Quotation?>
        LoadQuotationForUpdateAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        return await _dbContext.Quotations
            .Include(q => q.OpticalCustomer)
            .Include(q => q.Patient)
            .FirstOrDefaultAsync(
                q => q.Id == id,
                cancellationToken);
    }

    private async Task AddItemsAsync(
        Quotation quotation,
        IEnumerable<QuotationItemRequest> requests,
        CancellationToken cancellationToken)
    {
        foreach (var request in requests)
        {
            if (request.ProductId.HasValue)
            {
                var catalogItem =
                    await _dbContext
                        .SalesCatalogItems
                        .AsNoTracking()
                        .FirstOrDefaultAsync(
                            item =>
                                item.Id ==
                                    request.ProductId.Value &&
                                item.IsActive,
                            cancellationToken);

                if (catalogItem is null)
                {
                    throw new InvalidOperationException(
                        "CATALOG_ITEM_NOT_FOUND");
                }

                quotation.Items.Add(
                    new QuotationItem
                    {
                        Id = Guid.NewGuid(),

                        QuotationId =
                            quotation.Id,

                        ProductId =
                            catalogItem.Id,

                        ItemCode =
                            $"CAT-{catalogItem.SourceCatalogId:D4}",

                        Description =
                            BuildCatalogDescription(
                                catalogItem),

                        Quantity =
                            request.Quantity,

                        UnitPrice =
                            catalogItem
                                .SalePriceBeforeTax,

                        TaxRate =
                            catalogItem
                                .TaxRatePercent
                    });

                continue;
            }

            quotation.Items.Add(
                new QuotationItem
                {
                    Id = Guid.NewGuid(),

                    QuotationId =
                        quotation.Id,

                    ProductId = null,

                    ItemCode =
                        request.ItemCode?
                            .Trim(),

                    Description =
                        request.Description.Trim(),

                    Quantity =
                        request.Quantity,

                    UnitPrice =
                        request.UnitPrice,

                    TaxRate =
                        request.TaxRate
                });
        }
    }

    private static object? ValidateRequest(
        DateOnly issueDate,
        DateOnly validUntilDate,
        string? notes,
        IReadOnlyCollection<QuotationItemRequest> items)
    {
        if (
            validUntilDate <
            issueDate)
        {
            return new
            {
                code =
                    "INVALID_VALID_UNTIL_DATE",
                message =
                    "Valid until date cannot be before issue date."
            };
        }

        if (
            items is null ||
            items.Count == 0)
        {
            return new
            {
                code =
                    "QUOTATION_ITEMS_REQUIRED",
                message =
                    "At least one quotation item is required."
            };
        }

        foreach (var item in items)
        {
            if (item.Quantity <= 0m)
            {
                return new
                {
                    code =
                        "INVALID_ITEM_QUANTITY",

                    message =
                        "Item quantity must be greater than zero."
                };
            }

            if (
                item.ItemCode is not null &&
                item.ItemCode.Trim().Length > 50)
            {
                return new
                {
                    code =
                        "ITEM_CODE_TOO_LONG"
                };
            }

            if (!item.ProductId.HasValue)
            {
                if (
                    string.IsNullOrWhiteSpace(
                        item.Description))
                {
                    return new
                    {
                        code =
                            "ITEM_DESCRIPTION_REQUIRED",

                        message =
                            "Description is required for manual items."
                    };
                }

                if (
                    item.Description.Trim()
                        .Length > 300)
                {
                    return new
                    {
                        code =
                            "ITEM_DESCRIPTION_TOO_LONG"
                    };
                }

                if (item.UnitPrice < 0m)
                {
                    return new
                    {
                        code =
                            "INVALID_ITEM_PRICE",

                        message =
                            "Unit price cannot be negative."
                    };
                }

                if (
                    item.TaxRate < 0m ||
                    item.TaxRate > 100m)
                {
                    return new
                    {
                        code =
                            "INVALID_ITEM_TAX_RATE",

                        message =
                            "Tax rate must be between 0 and 100."
                    };
                }
            }
        }

        if (
            notes is not null &&
            notes.Trim().Length > 1000)
        {
            return new
            {
                code =
                    "INVALID_NOTES"
            };
        }

        return null;
    }

    private static bool IsValidTransition(
        QuotationStatus current,
        QuotationStatus next)
    {
        if (current == next)
        {
            return true;
        }

        return current switch
        {
            QuotationStatus.Draft =>
                next is
                    QuotationStatus.Sent or
                    QuotationStatus.Cancelled,

            QuotationStatus.Sent =>
                next is
                    QuotationStatus.Accepted or
                    QuotationStatus.Rejected or
                    QuotationStatus.Cancelled,

            QuotationStatus.Accepted =>
                next ==
                QuotationStatus.Cancelled,

            _ => false
        };
    }

    private static string GenerateFolio()
    {
        return
            $"COT-{DateTime.UtcNow:yyyyMMdd}-" +
            Guid.NewGuid()
                .ToString("N")[..6]
                .ToUpperInvariant();
    }

    private static string BuildCatalogDescription(
    SalesCatalogItem item)
{
    if (
        item.Type.Equals(
            "Servicio",
            StringComparison.OrdinalIgnoreCase))
    {
        return item.Product.Trim();
    }

    var ignoredValues =
        new HashSet<string>(
            StringComparer.OrdinalIgnoreCase)
        {
            "N/A",
            "No aplica"
        };

    var values =
        new[]
        {
            item.LensType,
            item.Material,
            item.BrandLine,
            item.SubBrand,
            item.Product,
            item.Treatment
        }
        .Where(value =>
            !string.IsNullOrWhiteSpace(value) &&
            !ignoredValues.Contains(value))
        .Distinct(
            StringComparer.OrdinalIgnoreCase);

    return string.Join(
        " | ",
        values);
}

    private static QuotationResponse ToResponse(
        Quotation quotation)
    {
        var patientName =
            quotation.Patient is null
                ? null
                : string.Join(
                    " ",
                    new[]
                    {
                        quotation.Patient.FirstName,
                        quotation.Patient.LastName,
                        quotation.Patient
                            .SecondLastName
                    }
                    .Where(value =>
                        !string.IsNullOrWhiteSpace(
                            value)));

        return new QuotationResponse(
            quotation.Id,
            quotation.Folio,
            quotation.OpticalCustomerId,
            quotation.OpticalCustomer.Code,
            quotation.OpticalCustomer.TradeName,
            quotation.PatientId,
            patientName,
            quotation.IssueDate,
            quotation.ValidUntilDate,
            quotation.Status.ToString(),
            quotation.DiscountPercentApplied,
            quotation.CreditEnabledApplied,
            quotation.CreditDaysApplied,
            quotation.CreditLimitApplied,
            quotation.Subtotal,
            quotation.DiscountAmount,
            quotation.TaxAmount,
            quotation.Total,
            quotation.Notes,
            quotation.CreatedAtUtc,
            quotation.UpdatedAtUtc,
            quotation.Items
                .Select(item =>
                    new QuotationItemResponse(
                        item.Id,
                        item.ProductId,
                        item.ItemCode,
                        item.Description,
                        item.Quantity,
                        item.UnitPrice,
                        item.TaxRate,
                        item.Subtotal,
                        item.TaxAmount,
                        item.Total))
                .ToArray());
    }

    private static string? Clean(
        string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }
}