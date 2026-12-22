using LensFlow.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LensFlow.Infrastructure.Persistence.Configurations;

public sealed class SalesOrderConfiguration
    : IEntityTypeConfiguration<SalesOrder>
{
    public void Configure(
        EntityTypeBuilder<SalesOrder> builder)
    {
        builder.ToTable(
            "SalesOrders",
            "sales");

        builder.HasKey(order => order.Id);

        builder.Property(order => order.Folio)
            .HasMaxLength(40)
            .IsRequired();

        builder.HasIndex(order => order.Folio)
            .IsUnique();

        builder.Property(order => order.Origin)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(order => order.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(order => order.DiscountPercentApplied)
            .HasPrecision(5, 2);

        builder.Property(order => order.CreditLimitApplied)
            .HasPrecision(18, 2);

        builder.Property(order => order.Subtotal)
            .HasPrecision(18, 2);

        builder.Property(order => order.DiscountAmount)
            .HasPrecision(18, 2);

        builder.Property(order => order.TaxAmount)
            .HasPrecision(18, 2);

        builder.Property(order => order.Total)
            .HasPrecision(18, 2);

        builder.Property(order => order.Notes)
            .HasMaxLength(1000);

        builder.Property(order => order.CreatedAtUtc)
            .IsRequired();

        builder.HasOne(order => order.Quotation)
            .WithOne(quotation => quotation.SalesOrder)
            .HasForeignKey<SalesOrder>(order => order.QuotationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(order => order.OpticalCustomer)
            .WithMany(customer => customer.SalesOrders)
            .HasForeignKey(order => order.OpticalCustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(order => order.Patient)
            .WithMany(patient => patient.SalesOrders)
            .HasForeignKey(order => order.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(order => order.QuotationId)
            .IsUnique()
            .HasFilter("[QuotationId] IS NOT NULL");

        builder.HasIndex(order => order.OpticalCustomerId);
        builder.HasIndex(order => order.PatientId);
        builder.HasIndex(order => order.OrderDate);
        builder.HasIndex(order => order.Status);
    }
}
