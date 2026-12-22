namespace LensFlow.Api.Contracts.SalesHistory;

public sealed record SalesHistoryEntryResponse(
    Guid OrderId,
    string OrderFolio,
    DateOnly Date,
    string Origin,
    string Status,
    Guid OpticalCustomerId,
    string OpticalCustomerCode,
    string OpticalCustomerTradeName,
    Guid? PatientId,
    string? PatientName,
    Guid? QuotationId,
    string? QuotationFolio,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal Total,
    bool CreditEnabledApplied,
    int CreditDaysApplied,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);
