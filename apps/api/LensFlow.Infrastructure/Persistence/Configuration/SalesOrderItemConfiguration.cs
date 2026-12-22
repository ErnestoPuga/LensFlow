using LensFlow.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LensFlow.Infrastructure.Persistence.Configurations;

public sealed class SalesOrderItemConfiguration
    : IEntityTypeConfiguration<SalesOrderItem>
{
    public void Configure(
        EntityTypeBuilder<SalesOrderItem> builder)
    {
        builder.ToTable(
            "SalesOrderItems",
            "sales");

        builder.HasKey(item => item.Id);

        builder.Property(item => item.ItemCode)
            .HasMaxLength(50);

        builder.Property(item => item.Description)
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(item => item.Quantity)
            .HasPrecision(18, 4)
            .IsRequired();

        builder.Property(item => item.UnitPrice)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(item => item.TaxRate)
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(item => item.Subtotal)
            .HasPrecision(18, 2);

        builder.Property(item => item.TaxAmount)
            .HasPrecision(18, 2);

        builder.Property(item => item.Total)
            .HasPrecision(18, 2);

        builder.HasOne(item => item.SalesOrder)
            .WithMany(order => order.Items)
            .HasForeignKey(item => item.SalesOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(item => item.SalesOrderId);
    }
}
