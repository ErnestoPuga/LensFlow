namespace LensFlow.Domain.Sales;

public sealed class Quotation
{
    public Guid Id { get; set; }

    public string Folio { get; set; } =
        string.Empty;

    public Guid OpticalCustomerId { get; set; }

    public OpticalCustomer OpticalCustomer { get; set; } =
        null!;

    public Guid? PatientId { get; set; }

    public Patient? Patient { get; set; }

    public DateOnly IssueDate { get; set; }

    public DateOnly ValidUntilDate { get; set; }

    public QuotationStatus Status { get; set; } =
        QuotationStatus.Draft;

    // Snapshot de condiciones comerciales
    public decimal DiscountPercentApplied { get; set; }

    public bool CreditEnabledApplied { get; set; }

    public int CreditDaysApplied { get; set; }

    public decimal CreditLimitApplied { get; set; }

    // Totales
    public decimal Subtotal { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal Total { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<QuotationItem> Items { get; set; } =
        new List<QuotationItem>();

    public SalesOrder? SalesOrder { get; set; }
}
