using LensFlow.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LensFlow.Infrastructure.Persistence.Configurations;

public sealed class QuotationConfiguration
    : IEntityTypeConfiguration<Quotation>
{
    public void Configure(
        EntityTypeBuilder<Quotation> builder)
    {
        builder.ToTable(
            "Quotations",
            "sales");

        builder.HasKey(
            quotation => quotation.Id);

        builder.Property(
                quotation => quotation.Folio)
            .HasMaxLength(40)
            .IsRequired();

        builder.HasIndex(
                quotation => quotation.Folio)
            .IsUnique();

        builder.Property(
                quotation => quotation.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(
                quotation =>
                    quotation.DiscountPercentApplied)
            .HasPrecision(5, 2);

        builder.Property(
                quotation =>
                    quotation.CreditLimitApplied)
            .HasPrecision(18, 2);

        builder.Property(
                quotation => quotation.Subtotal)
            .HasPrecision(18, 2);

        builder.Property(
                quotation =>
                    quotation.DiscountAmount)
            .HasPrecision(18, 2);

        builder.Property(
                quotation => quotation.TaxAmount)
            .HasPrecision(18, 2);

        builder.Property(
                quotation => quotation.Total)
            .HasPrecision(18, 2);

        builder.Property(
                quotation => quotation.Notes)
            .HasMaxLength(1000);

        builder.Property(
                quotation =>
                    quotation.CreatedAtUtc)
            .IsRequired();

        builder.HasOne(
                quotation =>
                    quotation.OpticalCustomer)
            .WithMany(
                customer =>
                    customer.Quotations)
            .HasForeignKey(
                quotation =>
                    quotation.OpticalCustomerId)
            .OnDelete(
                DeleteBehavior.Restrict);

        builder.HasOne(
                quotation =>
                    quotation.Patient)
            .WithMany(
                patient =>
                    patient.Quotations)
            .HasForeignKey(
                quotation =>
                    quotation.PatientId)
            .OnDelete(
                DeleteBehavior.Restrict);

        builder.HasIndex(
            quotation =>
                quotation.OpticalCustomerId);

        builder.HasIndex(
            quotation =>
                quotation.PatientId);

        builder.HasIndex(
            quotation =>
                quotation.IssueDate);

        builder.HasIndex(
            quotation =>
                quotation.Status);
    }
}