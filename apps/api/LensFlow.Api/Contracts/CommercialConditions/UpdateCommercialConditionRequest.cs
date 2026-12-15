namespace LensFlow.Api.Contracts.CommercialConditions;

public sealed record UpdateCommercialConditionRequest(
    decimal DiscountPercent,
    bool CreditEnabled,
    int CreditDays,
    decimal CreditLimit,
    string? Notes);