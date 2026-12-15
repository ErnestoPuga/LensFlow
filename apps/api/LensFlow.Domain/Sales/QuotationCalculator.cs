namespace LensFlow.Domain.Sales;

public static class QuotationCalculator
{
    public static void Recalculate(
        Quotation quotation)
    {
        decimal subtotal = 0m;
        decimal discountAmount = 0m;
        decimal taxAmount = 0m;
        decimal total = 0m;

        foreach (var item in quotation.Items)
        {
            item.Subtotal = RoundMoney(
                item.Quantity * item.UnitPrice);

            var itemDiscount = RoundMoney(
                item.Subtotal *
                quotation.DiscountPercentApplied /
                100m);

            var taxableBase = RoundMoney(
                item.Subtotal - itemDiscount);

            item.TaxAmount = RoundMoney(
                taxableBase *
                item.TaxRate /
                100m);

            item.Total = RoundMoney(
                taxableBase +
                item.TaxAmount);

            subtotal += item.Subtotal;
            discountAmount += itemDiscount;
            taxAmount += item.TaxAmount;
            total += item.Total;
        }

        quotation.Subtotal =
            RoundMoney(subtotal);

        quotation.DiscountAmount =
            RoundMoney(discountAmount);

        quotation.TaxAmount =
            RoundMoney(taxAmount);

        quotation.Total =
            RoundMoney(total);
    }

    private static decimal RoundMoney(
        decimal value)
    {
        return Math.Round(
            value,
            2,
            MidpointRounding.AwayFromZero);
    }
}