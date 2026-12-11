namespace LensFlow.Api.Contracts.Customers;

public sealed record UpdateCustomerRequest(
    string Code,
    string TradeName,
    string? LegalName,
    string? TaxId,
    string? ContactName,
    string? Phone,
    string? Email,
    string? Address,
    string? City,
    string? State,
    string? PostalCode);