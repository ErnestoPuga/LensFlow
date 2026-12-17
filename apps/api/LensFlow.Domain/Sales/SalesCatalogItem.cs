namespace LensFlow.Domain.Sales;

public sealed class SalesCatalogItem
{
    public Guid Id { get; set; }

    /// <summary>
    /// ID original de la hoja Catalogo de Lens Art.
    /// </summary>
    public int SourceCatalogId { get; set; }

    public string OriginalCategory { get; set; } = string.Empty;

    public string SelectionComplete { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;

    public string LensType { get; set; } = string.Empty;

    public string Material { get; set; } = string.Empty;

    public string BrandLine { get; set; } = string.Empty;

    public string SubBrand { get; set; } = string.Empty;

    public string Product { get; set; } = string.Empty;

    public string Treatment { get; set; } = string.Empty;

    /// <summary>
    /// Precio antes de IVA.
    /// Se conserva con mayor precisión para evitar pérdida
    /// al convertir desde el precio del catálogo.
    /// </summary>
    public decimal SalePriceBeforeTax { get; set; }

    /// <summary>
    /// Porcentaje expresado como 16.00, no como 0.16.
    /// </summary>
    public decimal TaxRatePercent { get; set; }

    /// <summary>
    /// Precio original del catálogo Lens Art con IVA incluido.
    /// Es la referencia comercial principal.
    /// </summary>
    public decimal SalePriceWithTax { get; set; }

    public string UnitNote { get; set; } = string.Empty;

    public int? SourcePage { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }
}