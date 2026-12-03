namespace LensFlow.Domain.Configuration;

public sealed class GeneralSettings
{
    public int Id { get; set; }

    public string CompanyName { get; set; } = string.Empty;

    public string? LegalName { get; set; }

    public string? TaxId { get; set; }

    public string TimeZone { get; set; } = "America/Mexico_City";

    public string CurrencyCode { get; set; } = "MXN";

    public string Locale { get; set; } = "es-MX";

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }
}