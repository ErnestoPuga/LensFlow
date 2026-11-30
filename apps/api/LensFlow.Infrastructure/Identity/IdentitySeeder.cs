using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LensFlow.Infrastructure.Identity;

public static class IdentitySeeder
{
    public static async Task SeedAsync(
        IServiceProvider serviceProvider,
        IConfiguration configuration)
    {
        using var scope = serviceProvider.CreateScope();

        var userManager =
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var roleManager =
            scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        const string administratorRole = "Administrator";

        if (!await roleManager.RoleExistsAsync(administratorRole))
        {
            var roleResult = await roleManager.CreateAsync(
                new IdentityRole<Guid>
                {
                    Id = Guid.NewGuid(),
                    Name = administratorRole
                });

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Unable to create Administrator role: " +
                    string.Join(", ", roleResult.Errors.Select(e => e.Description)));
            }
        }

        var email = configuration["Seed:Admin:Email"];
        var password = configuration["Seed:Admin:Password"];
        var firstName = configuration["Seed:Admin:FirstName"];
        var lastName = configuration["Seed:Admin:LastName"];

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Admin seed credentials are not configured.");
        }

        var user = await userManager.FindByEmailAsync(email);

        if (user is null)
        {
            user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                FirstName = firstName ?? "Administrador",
                LastName = lastName ?? "LensFlow",
                EmailConfirmed = true,
                IsActive = true,
                LockoutEnabled = true
            };

            var userResult =
                await userManager.CreateAsync(user, password);

            if (!userResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Unable to create administrator: " +
                    string.Join(", ", userResult.Errors.Select(e => e.Description)));
            }
        }

        if (!user.LockoutEnabled)
        {
            user.LockoutEnabled = true;

            var updateResult = await userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Unable to update administrator: " +
                    string.Join(", ", updateResult.Errors.Select(e => e.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(user, administratorRole))
        {
            var roleResult =
                await userManager.AddToRoleAsync(user, administratorRole);

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Unable to assign Administrator role: " +
                    string.Join(", ", roleResult.Errors.Select(e => e.Description)));
            }
        }
    }
}