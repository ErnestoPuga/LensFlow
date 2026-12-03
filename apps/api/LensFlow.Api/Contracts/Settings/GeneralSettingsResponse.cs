namespace LensFlow.Api.Contracts.Settings;

public sealed record GeneralSettingsResponse(
    string CompanyName,
    string? LegalName,
    string? TaxId,
    string TimeZone,
    string CurrencyCode,
    string Locale,
    DateTime? UpdatedAtUtc);