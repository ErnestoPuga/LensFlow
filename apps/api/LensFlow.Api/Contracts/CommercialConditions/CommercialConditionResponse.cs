namespace LensFlow.Api.Contracts.CommercialConditions;

public sealed record CommercialConditionResponse(
    Guid Id,
    Guid OpticalCustomerId,
    string OpticalCustomerCode,
    string OpticalCustomerTradeName,
    decimal DiscountPercent,
    bool CreditEnabled,
    int CreditDays,
    decimal CreditLimit,
    string? Notes,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);