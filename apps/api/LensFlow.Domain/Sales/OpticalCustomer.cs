namespace LensFlow.Domain.Sales;

public sealed class OpticalCustomer
{
    public Guid Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string TradeName { get; set; } = string.Empty;

    public string? LegalName { get; set; }

    public string? TaxId { get; set; }

    public string? ContactName { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? Address { get; set; }

    public string? City { get; set; }

    public string? State { get; set; }

    public string? PostalCode { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<Patient> Patients { get; set; } =
    new List<Patient>();

    public CommercialCondition? CommercialCondition
    {
        get;
        set;
    }

    public ICollection<Quotation> Quotations { get; set; } =
    new List<Quotation>();

    public ICollection<SalesOrder> SalesOrders { get; set; } =
    new List<SalesOrder>();
}
