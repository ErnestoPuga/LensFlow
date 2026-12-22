namespace LensFlow.Domain.Sales;

public sealed class Patient
{
    public Guid Id { get; set; }

    public Guid OpticalCustomerId { get; set; }

    public OpticalCustomer OpticalCustomer { get; set; } = null!;

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string? SecondLastName { get; set; }

    public DateOnly? BirthDate { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? Notes { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<Quotation> Quotations { get; set; } =
    new List<Quotation>();

    public ICollection<SalesOrder> SalesOrders { get; set; } =
    new List<SalesOrder>();
}
