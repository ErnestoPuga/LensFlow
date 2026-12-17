namespace LensFlow.Api.Contracts.SalesCatalog;

public sealed record SalesCatalogItemResponse(
    Guid Id,
    int SourceCatalogId,
    string OriginalCategory,
    string SelectionComplete,
    string Type,
    string LensType,
    string Material,
    string BrandLine,
    string SubBrand,
    string Product,
    string Treatment,
    decimal SalePriceBeforeTax,
    decimal TaxRatePercent,
    decimal SalePriceWithTax,
    string UnitNote,
    int? SourcePage,
    bool IsActive);