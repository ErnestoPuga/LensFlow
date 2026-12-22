namespace LensFlow.Domain.Sales;

public sealed class SalesOrderItem
{
    public Guid Id { get; set; }

    public Guid SalesOrderId { get; set; }

    public SalesOrder SalesOrder { get; set; } = null!;

    public Guid? ProductId { get; set; }

    public string? ItemCode { get; set; }

    public string Description { get; set; } = string.Empty;

    public decimal Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal TaxRate { get; set; }

    public decimal Subtotal { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal Total { get; set; }
}
