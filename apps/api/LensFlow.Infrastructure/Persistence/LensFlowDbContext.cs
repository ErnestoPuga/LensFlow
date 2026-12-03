using LensFlow.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using LensFlow.Domain.Configuration;

namespace LensFlow.Infrastructure.Persistence;

public sealed class LensFlowDbContext
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{

    public DbSet<GeneralSettings> GeneralSettings =>
    Set<GeneralSettings>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();

    public LensFlowDbContext(DbContextOptions<LensFlowDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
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
}