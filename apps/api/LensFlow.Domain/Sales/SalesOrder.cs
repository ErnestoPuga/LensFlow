namespace LensFlow.Domain.Sales;

public sealed class SalesOrder
{
    public Guid Id { get; set; }

    public string Folio { get; set; } = string.Empty;

    public Guid? QuotationId { get; set; }

    public Quotation? Quotation { get; set; }

    public OrderOrigin Origin { get; set; }

    public Guid OpticalCustomerId { get; set; }

    public OpticalCustomer OpticalCustomer { get; set; } = null!;

    public Guid? PatientId { get; set; }

    public Patient? Patient { get; set; }

    public DateOnly OrderDate { get; set; }

    public SalesOrderStatus Status { get; set; } =
        SalesOrderStatus.Draft;

    public decimal DiscountPercentApplied { get; set; }

    public bool CreditEnabledApplied { get; set; }

    public int CreditDaysApplied { get; set; }

    public decimal CreditLimitApplied { get; set; }

    public decimal Subtotal { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal Total { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public DateTime? ConfirmedAtUtc { get; set; }

    public DateTime? CancelledAtUtc { get; set; }

    public ICollection<SalesOrderItem> Items { get; set; } =
        new List<SalesOrderItem>();
}
