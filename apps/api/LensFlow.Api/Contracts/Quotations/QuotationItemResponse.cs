namespace LensFlow.Api.Contracts.Quotations;

public sealed record QuotationItemResponse(
    Guid Id,
    Guid? ProductId,
    string? ItemCode,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal TaxRate,
    decimal Subtotal,
    decimal TaxAmount,
    decimal Total);