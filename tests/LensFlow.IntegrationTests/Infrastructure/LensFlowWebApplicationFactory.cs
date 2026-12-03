using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using LensFlow.Api.Contracts.Auth;
using LensFlow.Application.Common.Authorization;
using LensFlow.Infrastructure.Identity;
using LensFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LensFlow.IntegrationTests.Infrastructure;

public sealed class LensFlowWebApplicationFactory
    : WebApplicationFactory<Program>
{
    public const string TestPassword = "Testing123!";
    public const string AdministratorEmail = "administrator@lensflow.test";

    private readonly SqliteConnection _connection =
        new("Data Source=:memory:");

    public LensFlowWebApplicationFactory()
    {
        _connection.Open();
    }

    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting(
            "ConnectionStrings:LensFlowDb",
            "Server=(localdb)\\mssqllocaldb;Database=LensFlowTests;Trusted_Connection=True");
        builder.UseSetting("Seed:Admin:Email", AdministratorEmail);
        builder.UseSetting("Seed:Admin:Password", TestPassword);
        builder.UseSetting("Seed:Admin:FirstName", "Integration");
        builder.UseSetting("Seed:Admin:LastName", "Administrator");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<LensFlowDbContext>();
            services.RemoveAll<DbContextOptions<LensFlowDbContext>>();
            services.RemoveAll<
                IDbContextOptionsConfiguration<LensFlowDbContext>>();
            services.RemoveAll<DbConnection>();

            services.AddDbContext<LensFlowDbContext>(options =>
                options.UseSqlite(_connection));

            using var serviceProvider =
                services.BuildServiceProvider();
            using var scope = serviceProvider.CreateScope();

            scope.ServiceProvider
                .GetRequiredService<LensFlowDbContext>()
                .Database
                .EnsureCreated();
        });
    }

    public HttpClient CreateAnonymousClient()
    {
        return CreateClient(
            new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
                BaseAddress = new Uri("https://localhost")
            });
    }

    public async Task<HttpClient> CreateAdministratorClientAsync()
    {
        var client = CreateAnonymousClient();

        await LoginAsync(client, AdministratorEmail);

        return client;
    }

    public async Task<HttpClient> CreateClientWithPermissionsAsync(
        params string[] permissions)
    {
        var suffix = Guid.NewGuid().ToString("N");
        var email = $"user-{suffix}@lensflow.test";

        using (var scope = Services.CreateScope())
        {
            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = scope.ServiceProvider
                .GetRequiredService<RoleManager<IdentityRole<Guid>>>();

            var role = new IdentityRole<Guid>
            {
                Id = Guid.NewGuid(),
                Name = $"TestRole-{suffix}"
            };

            EnsureSucceeded(
                await roleManager.CreateAsync(role));

            foreach (var permission in permissions.Distinct())
            {
                EnsureSucceeded(
                    await roleManager.AddClaimAsync(
                        role,
                        new Claim(
                            CustomClaimTypes.Permission,
                            permission)));
            }

            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                FirstName = "Integration",
                LastName = "User",
                EmailConfirmed = true,
                IsActive = true,
                LockoutEnabled = true
            };

            EnsureSucceeded(
                await userManager.CreateAsync(
                    user,
                    TestPassword));
            EnsureSucceeded(
                await userManager.AddToRoleAsync(
                    user,
                    role.Name));
        }

        var client = CreateAnonymousClient();

        await LoginAsync(client, email);

        return client;
    }

    public async Task<T> ExecuteDbContextAsync<T>(
        Func<LensFlowDbContext, Task<T>> action)
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider
            .GetRequiredService<LensFlowDbContext>();

        return await action(dbContext);
    }

    public async Task ExecuteDbContextAsync(
        Func<LensFlowDbContext, Task> action)
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider
            .GetRequiredService<LensFlowDbContext>();

        await action(dbContext);
    }

    public async Task<T> ExecuteScopeAsync<T>(
        Func<IServiceProvider, Task<T>> action)
    {
        using var scope = Services.CreateScope();

        return await action(scope.ServiceProvider);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _connection.Dispose();
        }
    }

    private static async Task LoginAsync(
        HttpClient client,
        string email)
    {
        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest(email, TestPassword));

        if (response.StatusCode != HttpStatusCode.OK)
        {
            throw new InvalidOperationException(
                $"Test login failed with status {(int)response.StatusCode}.");
        }
    }

    private static void EnsureSucceeded(
        IdentityResult result)
    {
        if (result.Succeeded)
        {
            return;
        }

        throw new InvalidOperationException(
            string.Join(
                ", ",
                result.Errors.Select(error => error.Description)));
    }

}
