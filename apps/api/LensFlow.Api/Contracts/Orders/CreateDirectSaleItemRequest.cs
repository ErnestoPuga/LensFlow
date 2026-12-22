namespace LensFlow.Api.Contracts.Orders;

public sealed record CreateDirectSaleItemRequest(
    Guid? ProductId,
    string? ItemCode,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal TaxRate);
