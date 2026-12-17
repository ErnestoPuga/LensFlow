using LensFlow.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LensFlow.Infrastructure.Persistence.Configurations;

public sealed class SalesCatalogItemConfiguration
    : IEntityTypeConfiguration<SalesCatalogItem>
{
    public void Configure(
        EntityTypeBuilder<SalesCatalogItem> builder)
    {
        builder.ToTable(
            "SalesCatalogItems",
            "sales");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.SourceCatalogId)
            .IsRequired();

        builder.HasIndex(x => x.SourceCatalogId)
            .IsUnique();

        builder.Property(x => x.OriginalCategory)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.SelectionComplete)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.Type)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.LensType)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.Material)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.BrandLine)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.SubBrand)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Product)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Treatment)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.SalePriceBeforeTax)
            .HasPrecision(18, 6)
            .IsRequired();

        builder.Property(x => x.TaxRatePercent)
            .HasPrecision(5, 2)
            .IsRequired();

        // Importante: el catálogo contiene al menos
        // un precio con 3 decimales.
        builder.Property(x => x.SalePriceWithTax)
            .HasPrecision(18, 3)
            .IsRequired();

        builder.Property(x => x.UnitNote)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.SourcePage);

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(x => x.CreatedAtUtc)
            .IsRequired();

        builder.Property(x => x.UpdatedAtUtc);

        builder.HasIndex(x => x.Type);
        builder.HasIndex(x => x.LensType);
        builder.HasIndex(x => x.Material);
        builder.HasIndex(x => x.BrandLine);
        builder.HasIndex(x => x.SubBrand);
        builder.HasIndex(x => x.Product);
        builder.HasIndex(x => x.Treatment);

        builder.HasIndex(x => new
        {
            x.Type,
            x.LensType,
            x.Material
        });
    }
}