namespace LensFlow.Domain.Sales;

public sealed class QuotationItem
{
    public Guid Id { get; set; }

    public Guid QuotationId { get; set; }

    public Quotation Quotation { get; set; } =
        null!;

    // Se enlazará al catálogo cuando llegue.
    public Guid? ProductId { get; set; }

    // Snapshot de lo cotizado.
    public string? ItemCode { get; set; }

    public string Description { get; set; } =
        string.Empty;

    public decimal Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal TaxRate { get; set; }

    public decimal Subtotal { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal Total { get; set; }
}