namespace LensFlow.Api.Contracts.CommercialConditions;

public sealed record CreateCommercialConditionRequest(
    Guid OpticalCustomerId,
    decimal DiscountPercent,
    bool CreditEnabled,
    int CreditDays,
    decimal CreditLimit,
    string? Notes);