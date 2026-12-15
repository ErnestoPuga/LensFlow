namespace LensFlow.Api.Contracts.Quotations;

public sealed record QuotationItemRequest(
 string? ItemCode,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal TaxRate);