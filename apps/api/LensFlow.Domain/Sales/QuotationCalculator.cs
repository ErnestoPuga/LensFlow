namespace LensFlow.Domain.Sales;

public static class QuotationCalculator
{
    public static void Recalculate(
        Quotation quotation)
    {
        var totals = RecalculateItems(
            quotation.Items,
            quotation.DiscountPercentApplied,
            item => item.Quantity,
            item => item.UnitPrice,
            item => item.TaxRate,
            (item, subtotal) => item.Subtotal = subtotal,
            (item, taxAmount) => item.TaxAmount = taxAmount,
            (item, total) => item.Total = total);

        ApplyTotals(
            totals,
            value => quotation.Subtotal = value,
            value => quotation.DiscountAmount = value,
            value => quotation.TaxAmount = value,
            value => quotation.Total = value);
    }

    public static void Recalculate(
        SalesOrder order)
    {
        var totals = RecalculateItems(
            order.Items,
            order.DiscountPercentApplied,
            item => item.Quantity,
            item => item.UnitPrice,
            item => item.TaxRate,
            (item, subtotal) => item.Subtotal = subtotal,
            (item, taxAmount) => item.TaxAmount = taxAmount,
            (item, total) => item.Total = total);

        ApplyTotals(
            totals,
            value => order.Subtotal = value,
            value => order.DiscountAmount = value,
            value => order.TaxAmount = value,
            value => order.Total = value);
    }

    private static CalculationTotals RecalculateItems<TItem>(
        IEnumerable<TItem> items,
        decimal discountPercent,
        Func<TItem, decimal> quantity,
        Func<TItem, decimal> unitPrice,
        Func<TItem, decimal> taxRate,
        Action<TItem, decimal> setSubtotal,
        Action<TItem, decimal> setTaxAmount,
        Action<TItem, decimal> setTotal)
    {
        decimal subtotal = 0m;
        decimal discountAmount = 0m;
        decimal taxAmount = 0m;
        decimal total = 0m;

        foreach (var item in items)
        {
            var itemSubtotal = RoundMoney(
                quantity(item) * unitPrice(item));
            var itemDiscount = RoundMoney(
                itemSubtotal * discountPercent / 100m);
            var taxableBase = RoundMoney(
                itemSubtotal - itemDiscount);
            var itemTaxAmount = RoundMoney(
                taxableBase * taxRate(item) / 100m);
            var itemTotal = RoundMoney(
                taxableBase + itemTaxAmount);

            setSubtotal(item, itemSubtotal);
            setTaxAmount(item, itemTaxAmount);
            setTotal(item, itemTotal);

            subtotal += itemSubtotal;
            discountAmount += itemDiscount;
            taxAmount += itemTaxAmount;
            total += itemTotal;
        }

        return new CalculationTotals(
            RoundMoney(subtotal),
            RoundMoney(discountAmount),
            RoundMoney(taxAmount),
            RoundMoney(total));
    }

    private static void ApplyTotals(
        CalculationTotals totals,
        Action<decimal> setSubtotal,
        Action<decimal> setDiscountAmount,
        Action<decimal> setTaxAmount,
        Action<decimal> setTotal)
    {
        setSubtotal(totals.Subtotal);
        setDiscountAmount(totals.DiscountAmount);
        setTaxAmount(totals.TaxAmount);
        setTotal(totals.Total);
    }

    private static decimal RoundMoney(
        decimal value)
    {
        return Math.Round(
            value,
            2,
            MidpointRounding.AwayFromZero);
    }

    private sealed record CalculationTotals(
        decimal Subtotal,
        decimal DiscountAmount,
        decimal TaxAmount,
        decimal Total);
}
