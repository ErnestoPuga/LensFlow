using LensFlow.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LensFlow.Infrastructure.Persistence.Configurations;

public sealed class QuotationItemConfiguration
    : IEntityTypeConfiguration<QuotationItem>
{
    public void Configure(
        EntityTypeBuilder<QuotationItem> builder)
    {
        builder.ToTable(
            "QuotationItems",
            "sales");

        builder.HasKey(
            item => item.Id);

        builder.Property(
                item => item.ItemCode)
            .HasMaxLength(50);

        builder.Property(
                item => item.Description)
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(
                item => item.Quantity)
            .HasPrecision(18, 4)
            .IsRequired();

        builder.Property(
                item => item.UnitPrice)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(
                item => item.TaxRate)
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(
                item => item.Subtotal)
            .HasPrecision(18, 2);

        builder.Property(
                item => item.TaxAmount)
            .HasPrecision(18, 2);

        builder.Property(
                item => item.Total)
            .HasPrecision(18, 2);

        builder.HasOne(
                item => item.Quotation)
            .WithMany(
                quotation => quotation.Items)
            .HasForeignKey(
                item => item.QuotationId)
            .OnDelete(
                DeleteBehavior.Cascade);

        builder.HasIndex(
            item => item.QuotationId);
    }
}