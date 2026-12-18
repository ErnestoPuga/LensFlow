using LensFlow.Api.Contracts.SalesCatalog;
using LensFlow.Domain.Sales;
using LensFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.Api.Controllers;

[ApiController]
[Route("api/v1/sales-catalog")]
public sealed class SalesCatalogController : ControllerBase
{
    private readonly LensFlowDbContext _dbContext;

    public SalesCatalogController(
        LensFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("services")]
    public async Task<
        ActionResult<
            IReadOnlyList<SalesCatalogItemResponse>>> GetServices(
        CancellationToken cancellationToken)
    {
        var items =
            await ActiveQuery()
                .Where(x =>
                    x.Type == "Servicio")
                .OrderBy(x =>
                    x.Product)
                .ToListAsync(
                    cancellationToken);

        return Ok(
            items
                .Select(ToResponse)
                .ToList());
    }

    [HttpGet("types")]
    public async Task<ActionResult<IReadOnlyList<string>>> GetTypes(
        CancellationToken cancellationToken)
    {
        var values =
            await ActiveQuery()
                .Select(x => x.Type)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync(cancellationToken);

        return Ok(values);
    }

    [HttpGet("lens-types")]
    public async Task<ActionResult<IReadOnlyList<string>>> GetLensTypes(
        [FromQuery] string type,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(type))
        {
            return BadRequest(new
            {
                code = "CATALOG_TYPE_REQUIRED",
                message = "Type is required."
            });
        }

        var values =
            await ActiveQuery()
                .Where(x => x.Type == type.Trim())
                .Select(x => x.LensType)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync(cancellationToken);

        return Ok(values);
    }

    [HttpGet("materials")]
    public async Task<ActionResult<IReadOnlyList<string>>> GetMaterials(
        [FromQuery] string type,
        [FromQuery] string lensType,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(type) ||
            string.IsNullOrWhiteSpace(lensType))
        {
            return BadRequest(new
            {
                code = "CATALOG_FILTERS_REQUIRED",
                message = "Type and lensType are required."
            });
        }

        var values =
            await ActiveQuery()
                .Where(x =>
                    x.Type == type.Trim() &&
                    x.LensType == lensType.Trim())
                .Select(x => x.Material)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync(cancellationToken);

        return Ok(values);
    }

    [HttpGet("brand-lines")]
    public async Task<ActionResult<IReadOnlyList<string>>> GetBrandLines(
        [FromQuery] string type,
        [FromQuery] string lensType,
        [FromQuery] string material,
        CancellationToken cancellationToken)
    {
        if (HasBlank(
            type,
            lensType,
            material))
        {
            return MissingFilters();
        }

        var values =
            await ActiveQuery()
                .Where(x =>
                    x.Type == type.Trim() &&
                    x.LensType == lensType.Trim() &&
                    x.Material == material.Trim())
                .Select(x => x.BrandLine)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync(cancellationToken);

        return Ok(values);
    }

    [HttpGet("sub-brands")]
    public async Task<ActionResult<IReadOnlyList<string>>> GetSubBrands(
        [FromQuery] string type,
        [FromQuery] string lensType,
        [FromQuery] string material,
        [FromQuery] string brandLine,
        CancellationToken cancellationToken)
    {
        if (HasBlank(
            type,
            lensType,
            material,
            brandLine))
        {
            return MissingFilters();
        }

        var values =
            await ActiveQuery()
                .Where(x =>
                    x.Type == type.Trim() &&
                    x.LensType == lensType.Trim() &&
                    x.Material == material.Trim() &&
                    x.BrandLine == brandLine.Trim())
                .Select(x => x.SubBrand)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync(cancellationToken);

        return Ok(values);
    }

    [HttpGet("products")]
    public async Task<ActionResult<IReadOnlyList<string>>> GetProducts(
        [FromQuery] string type,
        [FromQuery] string lensType,
        [FromQuery] string material,
        [FromQuery] string brandLine,
        [FromQuery] string subBrand,
        CancellationToken cancellationToken)
    {
        if (HasBlank(
            type,
            lensType,
            material,
            brandLine,
            subBrand))
        {
            return MissingFilters();
        }

        var values =
            await ActiveQuery()
                .Where(x =>
                    x.Type == type.Trim() &&
                    x.LensType == lensType.Trim() &&
                    x.Material == material.Trim() &&
                    x.BrandLine == brandLine.Trim() &&
                    x.SubBrand == subBrand.Trim())
                .Select(x => x.Product)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync(cancellationToken);

        return Ok(values);
    }

    [HttpGet("treatments")]
    public async Task<ActionResult<IReadOnlyList<string>>> GetTreatments(
        [FromQuery] string type,
        [FromQuery] string lensType,
        [FromQuery] string material,
        [FromQuery] string brandLine,
        [FromQuery] string subBrand,
        [FromQuery] string product,
        CancellationToken cancellationToken)
    {
        if (HasBlank(
            type,
            lensType,
            material,
            brandLine,
            subBrand,
            product))
        {
            return MissingFilters();
        }

        var values =
            await ActiveQuery()
                .Where(x =>
                    x.Type == type.Trim() &&
                    x.LensType == lensType.Trim() &&
                    x.Material == material.Trim() &&
                    x.BrandLine == brandLine.Trim() &&
                    x.SubBrand == subBrand.Trim() &&
                    x.Product == product.Trim())
                .Select(x => x.Treatment)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync(cancellationToken);

        return Ok(values);
    }

    [HttpGet("resolve")]
    public async Task<ActionResult<SalesCatalogItemResponse>> Resolve(
        [FromQuery] string type,
        [FromQuery] string lensType,
        [FromQuery] string material,
        [FromQuery] string brandLine,
        [FromQuery] string subBrand,
        [FromQuery] string product,
        [FromQuery] string treatment,
        CancellationToken cancellationToken)
    {
        if (HasBlank(
            type,
            lensType,
            material,
            brandLine,
            subBrand,
            product,
            treatment))
        {
            return MissingFilters();
        }

        var item =
            await ActiveQuery()
                .FirstOrDefaultAsync(
                    x =>
                        x.Type == type.Trim() &&
                        x.LensType == lensType.Trim() &&
                        x.Material == material.Trim() &&
                        x.BrandLine == brandLine.Trim() &&
                        x.SubBrand == subBrand.Trim() &&
                        x.Product == product.Trim() &&
                        x.Treatment == treatment.Trim(),
                    cancellationToken);

        if (item is null)
        {
            return NotFound(new
            {
                code = "CATALOG_ITEM_NOT_FOUND",
                message =
                    "No catalog item matches the selected combination."
            });
        }

        return Ok(ToResponse(item));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SalesCatalogItemResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var item =
            await ActiveQuery()
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (item is null)
        {
            return NotFound(new
            {
                code = "CATALOG_ITEM_NOT_FOUND",
                message = "Catalog item was not found."
            });
        }

        return Ok(ToResponse(item));
    }

    private IQueryable<SalesCatalogItem> ActiveQuery()
    {
        return _dbContext
            .SalesCatalogItems
            .AsNoTracking()
            .Where(x => x.IsActive);
    }

    private static bool HasBlank(
        params string[] values)
    {
        return values.Any(
            string.IsNullOrWhiteSpace);
    }

    private BadRequestObjectResult MissingFilters()
    {
        return BadRequest(new
        {
            code = "CATALOG_FILTERS_REQUIRED",
            message =
                "All previous catalog selections are required."
        });
    }

    private static SalesCatalogItemResponse ToResponse(
        SalesCatalogItem item)
    {
        return new SalesCatalogItemResponse(
            item.Id,
            item.SourceCatalogId,
            item.OriginalCategory,
            item.SelectionComplete,
            item.Type,
            item.LensType,
            item.Material,
            item.BrandLine,
            item.SubBrand,
            item.Product,
            item.Treatment,
            item.SalePriceBeforeTax,
            item.TaxRatePercent,
            item.SalePriceWithTax,
            item.UnitNote,
            item.SourcePage,
            item.IsActive);
    }
}