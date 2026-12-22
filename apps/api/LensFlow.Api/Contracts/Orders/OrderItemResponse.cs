namespace LensFlow.Api.Contracts.Orders;

public sealed record OrderItemResponse(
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
