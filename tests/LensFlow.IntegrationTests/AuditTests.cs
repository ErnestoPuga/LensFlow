using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LensFlow.Api.Contracts.Audit;
using LensFlow.Api.Contracts.Branches;
using LensFlow.Api.Contracts.Users;
using LensFlow.Application.Common.Authorization;
using LensFlow.Domain.Auditing;
using LensFlow.Infrastructure.Identity;
using LensFlow.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.IntegrationTests;

public sealed class AuditTests
    : IClassFixture<LensFlowWebApplicationFactory>
{
    private readonly LensFlowWebApplicationFactory _factory;

    public AuditTests(LensFlowWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Modification_CreatesAuditLogWithRequestContext()
    {
        await ClearAuditLogsAsync();
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Branches.Manage);
        var createResponse = await client.PostAsJsonAsync(
            "/api/v1/branches",
            CreateBranchRequest());
        createResponse.EnsureSuccessStatusCode();
        var branch = (await createResponse.Content
            .ReadFromJsonAsync<BranchResponse>())!;
        await ClearAuditLogsAsync();

        var updateResponse = await client.PutAsJsonAsync(
            $"/api/v1/branches/{branch.Id}",
            new UpdateBranchRequest(
                branch.Code,
                "Audited branch",
                branch.Address,
                branch.City,
                branch.State));

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var audit = await GetSingleBranchAuditAsync(branch.Id);
        Assert.Equal("MODIFIED", audit.Action);
        Assert.Equal("PUT", audit.HttpMethod);
        Assert.Equal($"/api/v1/branches/{branch.Id}", audit.RequestPath);
        Assert.NotNull(audit.UserId);
        Assert.False(string.IsNullOrWhiteSpace(audit.CorrelationId));
    }

    [Fact]
    public async Task Modification_OldAndNewValuesContainOnlyChangedFields()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Branches.Manage);
        var createResponse = await client.PostAsJsonAsync(
            "/api/v1/branches",
            CreateBranchRequest());
        createResponse.EnsureSuccessStatusCode();
        var branch = (await createResponse.Content
            .ReadFromJsonAsync<BranchResponse>())!;
        await ClearAuditLogsAsync();

        var response = await client.PutAsJsonAsync(
            $"/api/v1/branches/{branch.Id}",
            new UpdateBranchRequest(
                branch.Code,
                "Only name changed",
                branch.Address,
                branch.City,
                branch.State));
        response.EnsureSuccessStatusCode();

        var audit = await GetSingleBranchAuditAsync(branch.Id);
        var oldProperties = ReadPropertyNames(audit.OldValues);
        var newProperties = ReadPropertyNames(audit.NewValues);

        Assert.Equal(oldProperties, newProperties);
        Assert.Contains("Name", oldProperties);
        Assert.Contains("UpdatedAtUtc", oldProperties);
        Assert.DoesNotContain("Code", oldProperties);
        Assert.DoesNotContain("Address", oldProperties);
        Assert.DoesNotContain("City", oldProperties);
        Assert.DoesNotContain("State", oldProperties);
        Assert.DoesNotContain("IsActive", oldProperties);
        Assert.DoesNotContain("CreatedAtUtc", oldProperties);
    }

    [Fact]
    public async Task UserChanges_DoNotAuditSensitiveIdentityFields()
    {
        await ClearAuditLogsAsync();
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Users.Manage);

        var response = await client.PostAsJsonAsync(
            "/api/v1/users",
            new CreateUserRequest(
                $"sensitive-{Guid.NewGuid():N}@lensflow.test",
                "Sensitive",
                "Check",
                LensFlowWebApplicationFactory.TestPassword));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var logs = await _factory.ExecuteDbContextAsync(
            dbContext => dbContext.AuditLogs
                .AsNoTracking()
                .Where(log => log.EntityName == nameof(ApplicationUser))
                .ToListAsync());
        Assert.NotEmpty(logs);

        var serializedValues = string.Join(
            " ",
            logs.SelectMany(log => new[]
            {
                log.OldValues,
                log.NewValues
            }).Where(value => value is not null));

        Assert.DoesNotContain(
            "PasswordHash",
            serializedValues,
            StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(
            "SecurityStamp",
            serializedValues,
            StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(
            "AuthenticatorKey",
            serializedValues,
            StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(
            "Token",
            serializedValues,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetAudit_RequiresAuditViewPermission()
    {
        using var unauthorizedClient =
            _factory.CreateAnonymousClient();
        using var forbiddenClient = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Users.View);
        using var authorizedClient = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Audit.View);

        var unauthorizedResponse =
            await unauthorizedClient.GetAsync("/api/v1/audit");
        var forbiddenResponse =
            await forbiddenClient.GetAsync("/api/v1/audit");
        var authorizedResponse =
            await authorizedClient.GetAsync("/api/v1/audit");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            unauthorizedResponse.StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            forbiddenResponse.StatusCode);
        Assert.Equal(
            HttpStatusCode.OK,
            authorizedResponse.StatusCode);
        Assert.NotNull(await authorizedResponse.Content
            .ReadFromJsonAsync<AuditLogResponse[]>());
    }

    private async Task ClearAuditLogsAsync()
    {
        await _factory.ExecuteDbContextAsync(async dbContext =>
        {
            var logs = await dbContext.AuditLogs.ToListAsync();
            dbContext.AuditLogs.RemoveRange(logs);
            await dbContext.SaveChangesAsync();
        });
    }

    private async Task<AuditLog> GetSingleBranchAuditAsync(
        Guid branchId)
    {
        return await _factory.ExecuteDbContextAsync(
            dbContext => dbContext.AuditLogs
                .AsNoTracking()
                .SingleAsync(log =>
                    log.EntityName == "Branch" &&
                    log.EntityId == branchId.ToString() &&
                    log.Action == "MODIFIED"));
    }

    private static string[] ReadPropertyNames(string? json)
    {
        Assert.False(string.IsNullOrWhiteSpace(json));
        using var document = JsonDocument.Parse(json);

        return document.RootElement
            .EnumerateObject()
            .Select(property => property.Name)
            .OrderBy(name => name)
            .ToArray();
    }

    private static CreateBranchRequest CreateBranchRequest()
    {
        return new CreateBranchRequest(
            $"A-{Guid.NewGuid():N}"[..12],
            "Audit branch",
            "Audit address",
            "Mexico City",
            "CDMX");
    }
}
