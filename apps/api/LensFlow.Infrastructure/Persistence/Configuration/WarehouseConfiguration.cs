using LensFlow.Domain.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LensFlow.Infrastructure.Persistence.Configurations;

public sealed class WarehouseConfiguration
    : IEntityTypeConfiguration<Warehouse>
{
    public void Configure(EntityTypeBuilder<Warehouse> builder)
    {
        builder.ToTable("Warehouses", "configuration");

        builder.HasKey(warehouse => warehouse.Id);

        builder.Property(warehouse => warehouse.Code)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(warehouse => warehouse.Name)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(warehouse => warehouse.Description)
            .HasMaxLength(300);

        builder.Property(warehouse => warehouse.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(warehouse => new
        {
            warehouse.BranchId,
            warehouse.Code
        })
        .IsUnique();

        builder.HasOne<Branch>()
            .WithMany()
            .HasForeignKey(warehouse => warehouse.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}