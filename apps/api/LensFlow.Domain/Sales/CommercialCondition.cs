namespace LensFlow.Domain.Sales;

public sealed class CommercialCondition
{
    public Guid Id { get; set; }

    public Guid OpticalCustomerId { get; set; }

    public OpticalCustomer OpticalCustomer { get; set; } =
        null!;

    public decimal DiscountPercent { get; set; }

    public bool CreditEnabled { get; set; }

    public int CreditDays { get; set; }

    public decimal CreditLimit { get; set; }

    public string? Notes { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }
}