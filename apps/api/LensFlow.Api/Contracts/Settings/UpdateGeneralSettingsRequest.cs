namespace LensFlow.Api.Contracts.Settings;

public sealed record UpdateGeneralSettingsRequest(
    string CompanyName,
    string? LegalName,
    string? TaxId,
    string TimeZone,
    string CurrencyCode,
    string Locale);