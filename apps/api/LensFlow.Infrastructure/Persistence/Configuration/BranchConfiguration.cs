using LensFlow.Domain.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LensFlow.Infrastructure.Persistence.Configurations;

public sealed class BranchConfiguration
    : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> builder)
    {
        builder.ToTable("Branches", "configuration");

        builder.HasKey(branch => branch.Id);

        builder.Property(branch => branch.Code)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(branch => branch.Name)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(branch => branch.Address)
            .HasMaxLength(300);

        builder.Property(branch => branch.City)
            .HasMaxLength(100);

        builder.Property(branch => branch.State)
            .HasMaxLength(100);

        builder.Property(branch => branch.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(branch => branch.Code)
            .IsUnique();

        builder.HasIndex(branch => branch.Name);
    }
}