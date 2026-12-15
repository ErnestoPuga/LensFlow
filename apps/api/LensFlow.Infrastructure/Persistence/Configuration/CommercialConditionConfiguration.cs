using LensFlow.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LensFlow.Infrastructure.Persistence.Configurations;

public sealed class CommercialConditionConfiguration
    : IEntityTypeConfiguration<CommercialCondition>
{
    public void Configure(
        EntityTypeBuilder<CommercialCondition> builder)
    {
        builder.ToTable(
            "CommercialConditions",
            "sales");

        builder.HasKey(condition => condition.Id);

        builder.Property(
                condition => condition.DiscountPercent)
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(
                condition => condition.CreditDays)
            .IsRequired();

        builder.Property(
                condition => condition.CreditLimit)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(condition => condition.Notes)
            .HasMaxLength(1000);

        builder.Property(
                condition => condition.CreatedAtUtc)
            .IsRequired();

        builder.HasOne(
                condition =>
                    condition.OpticalCustomer)
            .WithOne(
                customer =>
                    customer.CommercialCondition)
            .HasForeignKey<CommercialCondition>(
                condition =>
                    condition.OpticalCustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(
                condition =>
                    condition.OpticalCustomerId)
            .IsUnique();
    }
}