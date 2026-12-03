using LensFlow.Domain.Auditing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LensFlow.Infrastructure.Persistence.Configurations;

public sealed class AuditLogConfiguration
    : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(
        EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable(
            "AuditLogs",
            "configuration");

        builder.HasKey(audit => audit.Id);

        builder.Property(audit => audit.UserEmail)
            .HasMaxLength(256);

        builder.Property(audit => audit.Action)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(audit => audit.EntityName)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(audit => audit.EntityId)
            .HasMaxLength(100);

        builder.Property(audit => audit.IpAddress)
            .HasMaxLength(64);

        builder.Property(audit => audit.CorrelationId)
            .HasMaxLength(100);

        builder.Property(audit => audit.HttpMethod)
            .HasMaxLength(10);

        builder.Property(audit => audit.RequestPath)
            .HasMaxLength(500);

        builder.Property(audit => audit.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(audit => audit.CreatedAtUtc);

        builder.HasIndex(audit => audit.UserId);

        builder.HasIndex(audit => new
        {
            audit.EntityName,
            audit.EntityId
        });
    }
}
