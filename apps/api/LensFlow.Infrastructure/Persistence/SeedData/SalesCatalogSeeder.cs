using System.Reflection;
using System.Text.Json;
using LensFlow.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.Infrastructure.Persistence.SeedData;

public static class SalesCatalogSeeder
{
    public static async Task SeedAsync(
        LensFlowDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        var assembly =
            typeof(SalesCatalogSeeder).Assembly;

        var resourceName =
            assembly
                .GetManifestResourceNames()
                .SingleOrDefault(name =>
                    name.EndsWith(
                        "lens-art-sales-catalog.json",
                        StringComparison.OrdinalIgnoreCase));

        if (resourceName is null)
        {
            throw new InvalidOperationException(
                "No se encontró el recurso embebido del catálogo Lens Art.");
        }

        await using var stream =
            assembly.GetManifestResourceStream(
                resourceName);

        if (stream is null)
        {
            throw new InvalidOperationException(
                "No fue posible abrir el catálogo Lens Art.");
        }

        var records =
            await JsonSerializer
                .DeserializeAsync<
                    List<SalesCatalogSeedRecord>>(
                    stream,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    },
                    cancellationToken);

        if (
            records is null ||
            records.Count == 0
        )
        {
            throw new InvalidOperationException(
                "El catálogo Lens Art está vacío.");
        }

        var sourceIds =
            await dbContext
                .SalesCatalogItems
                .Select(x =>
                    x.SourceCatalogId)
                .ToHashSetAsync(
                    cancellationToken);

        var now =
            DateTime.UtcNow;

        var newItems =
            records
                .Where(record =>
                    !sourceIds.Contains(
                        record.SourceCatalogId))
                .Select(record =>
                    new SalesCatalogItem
                    {
                        Id =
                            Guid.NewGuid(),

                        SourceCatalogId =
                            record.SourceCatalogId,

                        OriginalCategory =
                            record.OriginalCategory.Trim(),

                        SelectionComplete =
                            record.SelectionComplete.Trim(),

                        Type =
                            record.Type.Trim(),

                        LensType =
                            record.LensType.Trim(),

                        Material =
                            record.Material.Trim(),

                        BrandLine =
                            record.BrandLine.Trim(),

                        SubBrand =
                            record.SubBrand.Trim(),

                        Product =
                            record.Product.Trim(),

                        Treatment =
                            record.Treatment.Trim(),

                        SalePriceBeforeTax =
                            record.SalePriceBeforeTax,

                        TaxRatePercent =
                            record.TaxRatePercent,

                        SalePriceWithTax =
                            record.SalePriceWithTax,

                        UnitNote =
                            record.UnitNote.Trim(),

                        SourcePage =
                            record.SourcePage,

                        IsActive =
                            record.IsActive,

                        CreatedAtUtc =
                            now
                    })
                .ToList();

        if (newItems.Count == 0)
        {
            return;
        }

        await dbContext
            .SalesCatalogItems
            .AddRangeAsync(
                newItems,
                cancellationToken);

        await dbContext
            .SaveChangesAsync(
                cancellationToken);
    }

    private sealed class SalesCatalogSeedRecord
    {
        public int SourceCatalogId { get; init; }

        public string OriginalCategory { get; init; }
            = string.Empty;

        public string SelectionComplete { get; init; }
            = string.Empty;

        public string Type { get; init; }
            = string.Empty;

        public string LensType { get; init; }
            = string.Empty;

        public string Material { get; init; }
            = string.Empty;

        public string BrandLine { get; init; }
            = string.Empty;

        public string SubBrand { get; init; }
            = string.Empty;

        public string Product { get; init; }
            = string.Empty;

        public string Treatment { get; init; }
            = string.Empty;

        public decimal SalePriceBeforeTax { get; init; }

        public decimal TaxRatePercent { get; init; }

        public decimal SalePriceWithTax { get; init; }

        public string UnitNote { get; init; }
            = string.Empty;

        public int? SourcePage { get; init; }

        public bool IsActive { get; init; }
    }
}