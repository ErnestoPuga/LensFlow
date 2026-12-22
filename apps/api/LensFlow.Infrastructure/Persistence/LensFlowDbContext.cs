using System.Globalization;
using System.Text.Json;
using LensFlow.Application.Common.Auditing;
using LensFlow.Domain.Auditing;
using LensFlow.Domain.Configuration;
using LensFlow.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using LensFlow.Domain.Sales;

namespace LensFlow.Infrastructure.Persistence;

public sealed class LensFlowDbContext
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    private readonly ICurrentUserContext _currentUserContext;

    public LensFlowDbContext(
        DbContextOptions<LensFlowDbContext> options,
        ICurrentUserContext currentUserContext)
        : base(options)
    {
        _currentUserContext = currentUserContext;
    }

    public DbSet<GeneralSettings> GeneralSettings =>
        Set<GeneralSettings>();

    public DbSet<Branch> Branches =>
        Set<Branch>();

    public DbSet<Warehouse> Warehouses =>
        Set<Warehouse>();

    public DbSet<AuditLog> AuditLogs =>
        Set<AuditLog>();

    public DbSet<OpticalCustomer> OpticalCustomers =>
        Set<OpticalCustomer>();

    public DbSet<Patient> Patients =>
        Set<Patient>();

    public override int SaveChanges()
    {
        AddAuditLogs();

        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        AddAuditLogs();

        return base.SaveChangesAsync(cancellationToken);
    }

    public DbSet<Quotation> Quotations =>
    Set<Quotation>();

    public DbSet<QuotationItem> QuotationItems =>
    Set<QuotationItem>();

    public DbSet<SalesCatalogItem> SalesCatalogItems
    => Set<SalesCatalogItem>();

    public DbSet<SalesOrder> SalesOrders =>
        Set<SalesOrder>();

    public DbSet<SalesOrderItem> SalesOrderItems =>
        Set<SalesOrderItem>();

    public DbSet<CommercialCondition>
    CommercialConditions =>
        Set<CommercialCondition>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ApplicationUser>()
            .ToTable("Users", "security");

        modelBuilder.Entity<IdentityRole<Guid>>()
            .ToTable("Roles", "security");

        modelBuilder.Entity<IdentityUserRole<Guid>>()
            .ToTable("UserRoles", "security");

        modelBuilder.Entity<IdentityUserClaim<Guid>>()
            .ToTable("UserClaims", "security");

        modelBuilder.Entity<IdentityUserLogin<Guid>>()
            .ToTable("UserLogins", "security");

        modelBuilder.Entity<IdentityRoleClaim<Guid>>()
            .ToTable("RoleClaims", "security");

        modelBuilder.Entity<IdentityUserToken<Guid>>()
            .ToTable("UserTokens", "security");

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(LensFlowDbContext).Assembly);
    }

    private void AddAuditLogs()
    {
        ChangeTracker.DetectChanges();

        var entries = ChangeTracker
            .Entries()
            .Where(entry =>
                ShouldAuditEntity(entry) &&
                entry.State is
                    EntityState.Added or
                    EntityState.Modified or
                    EntityState.Deleted)
            .ToArray();

        foreach (var entry in entries)
        {
            var auditLog = CreateAuditLog(entry);

            if (auditLog is not null)
            {
                AuditLogs.Add(auditLog);
            }
        }
    }

    private AuditLog? CreateAuditLog(
        EntityEntry entry)
    {
        var oldValues =
            new Dictionary<string, object?>();

        var newValues =
            new Dictionary<string, object?>();

        foreach (var property in entry.Properties)
        {
            if (ShouldIgnoreProperty(
                property.Metadata.Name))
            {
                continue;
            }

            switch (entry.State)
            {
                case EntityState.Added:

                    newValues[property.Metadata.Name] =
                        property.CurrentValue;

                    break;

                case EntityState.Deleted:

                    oldValues[property.Metadata.Name] =
                        property.OriginalValue;

                    break;

                case EntityState.Modified:

                    if (!property.IsModified)
                    {
                        continue;
                    }

                    if (Equals(
                        property.OriginalValue,
                        property.CurrentValue))
                    {
                        continue;
                    }

                    oldValues[property.Metadata.Name] =
                        property.OriginalValue;

                    newValues[property.Metadata.Name] =
                        property.CurrentValue;

                    break;
            }
        }

        if (entry.State == EntityState.Modified &&
            oldValues.Count == 0 &&
            newValues.Count == 0)
        {
            return null;
        }

        return new AuditLog
        {
            Id = Guid.NewGuid(),

            UserId =
                _currentUserContext.UserId,

            UserEmail =
                _currentUserContext.Email,

            Action =
                entry.State.ToString().ToUpperInvariant(),

            EntityName =
                entry.Metadata.ClrType.Name,

            EntityId =
                GetPrimaryKey(entry),

            OldValues =
                oldValues.Count > 0
                    ? JsonSerializer.Serialize(oldValues)
                    : null,

            NewValues =
                newValues.Count > 0
                    ? JsonSerializer.Serialize(newValues)
                    : null,

            IpAddress =
                _currentUserContext.IpAddress,

            CorrelationId =
                _currentUserContext.CorrelationId,

            HttpMethod =
                _currentUserContext.HttpMethod,

            RequestPath =
                _currentUserContext.RequestPath,

            CreatedAtUtc =
                DateTime.UtcNow
        };
    }

    private static string? GetPrimaryKey(
        EntityEntry entry)
    {
        var primaryKey =
            entry.Metadata.FindPrimaryKey();

        if (primaryKey is null)
        {
            return null;
        }

        var values = primaryKey.Properties
            .Select(property =>
                Convert.ToString(
                    entry.Property(property.Name)
                        .CurrentValue,
                    CultureInfo.InvariantCulture))
            .Where(value =>
                !string.IsNullOrWhiteSpace(value))
            .ToArray();

        return values.Length == 0
            ? null
            : string.Join("|", values);
    }

    private static bool ShouldAuditEntity(
        EntityEntry entry)
    {
        return entry.Entity is not AuditLog &&
               entry.Entity is not IdentityUserToken<Guid> &&
               entry.Entity is not IdentityUserLogin<Guid>;
    }

    private static bool ShouldIgnoreProperty(
        string propertyName)
    {
        return propertyName is
            nameof(ApplicationUser.PasswordHash)
            or nameof(ApplicationUser.SecurityStamp)
            or nameof(ApplicationUser.ConcurrencyStamp)
            or nameof(ApplicationUser.NormalizedEmail)
            or nameof(ApplicationUser.NormalizedUserName)
            or nameof(ApplicationUser.AccessFailedCount)
            or nameof(ApplicationUser.LockoutEnd);
    }
}
