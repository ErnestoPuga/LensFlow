using LensFlow.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LensFlow.Infrastructure.Persistence.Configurations;

public sealed class OpticalCustomerConfiguration
    : IEntityTypeConfiguration<OpticalCustomer>
{
    public void Configure(
        EntityTypeBuilder<OpticalCustomer> builder)
    {
        builder.ToTable(
            "OpticalCustomers",
            "sales");

        builder.HasKey(customer => customer.Id);

        builder.Property(customer => customer.Code)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(customer => customer.TradeName)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(customer => customer.LegalName)
            .HasMaxLength(200);

        builder.Property(customer => customer.TaxId)
            .HasMaxLength(20);

        builder.Property(customer => customer.ContactName)
            .HasMaxLength(150);

        builder.Property(customer => customer.Phone)
            .HasMaxLength(30);

        builder.Property(customer => customer.Email)
            .HasMaxLength(150);

        builder.Property(customer => customer.Address)
            .HasMaxLength(300);

        builder.Property(customer => customer.City)
            .HasMaxLength(100);

        builder.Property(customer => customer.State)
            .HasMaxLength(100);

        builder.Property(customer => customer.PostalCode)
            .HasMaxLength(15);

        builder.Property(customer => customer.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(customer => customer.Code)
            .IsUnique();

        builder.HasIndex(customer => customer.TradeName);

        builder.HasIndex(customer => customer.TaxId);
    }
}