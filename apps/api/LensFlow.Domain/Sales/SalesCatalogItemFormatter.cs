namespace LensFlow.Domain.Sales;

public static class SalesCatalogItemFormatter
{
    public static string BuildCode(
        SalesCatalogItem item)
    {
        return $"CAT-{item.SourceCatalogId:D4}";
    }

    public static string BuildDescription(
        SalesCatalogItem item)
    {
        if (item.Type.Equals(
            "Servicio",
            StringComparison.OrdinalIgnoreCase))
        {
            return item.Product.Trim();
        }

        var ignoredValues =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase)
            {
                "N/A",
                "No aplica"
            };

        var values = new[]
            {
                item.LensType,
                item.Material,
                item.BrandLine,
                item.SubBrand,
                item.Product,
                item.Treatment
            }
            .Where(value =>
                !string.IsNullOrWhiteSpace(value) &&
                !ignoredValues.Contains(value))
            .Distinct(StringComparer.OrdinalIgnoreCase);

        return string.Join(" | ", values);
    }
}
