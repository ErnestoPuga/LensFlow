using LensFlow.Domain.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LensFlow.Infrastructure.Persistence.Configurations;

public sealed class GeneralSettingsConfiguration
    : IEntityTypeConfiguration<GeneralSettings>
{
    public void Configure(
        EntityTypeBuilder<GeneralSettings> builder)
    {
        builder.ToTable(
            "GeneralSettings",
            "configuration");

        builder.HasKey(settings => settings.Id);

        builder.Property(settings => settings.Id)
            .ValueGeneratedNever();

        builder.Property(settings => settings.CompanyName)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(settings => settings.LegalName)
            .HasMaxLength(200);

        builder.Property(settings => settings.TaxId)
            .HasMaxLength(20);

        builder.Property(settings => settings.TimeZone)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(settings => settings.CurrencyCode)
            .HasMaxLength(3)
            .IsRequired();

        builder.Property(settings => settings.Locale)
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(settings => settings.CreatedAtUtc)
            .IsRequired();
    }
}