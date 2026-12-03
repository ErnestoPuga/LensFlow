using System.Net;
using System.Net.Http.Json;
using LensFlow.Api.Contracts.Settings;
using LensFlow.Application.Common.Authorization;
using LensFlow.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.IntegrationTests;

public sealed class SettingsTests
    : IClassFixture<LensFlowWebApplicationFactory>
{
    private readonly LensFlowWebApplicationFactory _factory;

    public SettingsTests(LensFlowWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Get_WhenRecordDoesNotExist_ReturnsDefaults()
    {
        await RemoveSettingsAsync();
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Settings.View);

        var response = await client.GetAsync("/api/v1/settings");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var settings = await response.Content
            .ReadFromJsonAsync<GeneralSettingsResponse>();
        Assert.NotNull(settings);
        Assert.Equal("Lens Art", settings.CompanyName);
        Assert.Equal("MXN", settings.CurrencyCode);
        Assert.Equal("America/Mexico_City", settings.TimeZone);
    }

    [Fact]
    public async Task Update_WhenRecordDoesNotExist_CreatesIdOne()
    {
        await RemoveSettingsAsync();
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Settings.Manage);

        var response = await client.PutAsJsonAsync(
            "/api/v1/settings",
            CreateRequest("LensFlow Mexico"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var ids = await _factory.ExecuteDbContextAsync(
            dbContext => dbContext.GeneralSettings
                .Select(settings => settings.Id)
                .ToArrayAsync());
        Assert.Equal(new[] { 1 }, ids);
    }

    [Fact]
    public async Task Update_WhenRecordExists_UpdatesSameRecord()
    {
        await RemoveSettingsAsync();
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Settings.Manage);
        var firstResponse = await client.PutAsJsonAsync(
            "/api/v1/settings",
            CreateRequest("First company"));
        firstResponse.EnsureSuccessStatusCode();

        var response = await client.PutAsJsonAsync(
            "/api/v1/settings",
            CreateRequest("Updated company"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rows = await _factory.ExecuteDbContextAsync(
            dbContext => dbContext.GeneralSettings
                .Select(settings => new
                {
                    settings.Id,
                    settings.CompanyName
                })
                .ToArrayAsync());
        var row = Assert.Single(rows);
        Assert.Equal(1, row.Id);
        Assert.Equal("Updated company", row.CompanyName);
    }

    [Theory]
    [InlineData("MX")]
    [InlineData("MXNN")]
    public async Task Update_WithInvalidCurrencyCode_ReturnsBadRequest(
        string currencyCode)
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Settings.Manage);
        var request = CreateRequest("LensFlow") with
        {
            CurrencyCode = currencyCode
        };

        var response = await client.PutAsJsonAsync(
            "/api/v1/settings",
            request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "INVALID_CURRENCY",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Get_WithoutSettingsView_ReturnsForbidden()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Settings.Manage);

        var response = await client.GetAsync("/api/v1/settings");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Update_WithoutSettingsManage_ReturnsForbidden()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(Permissions.Settings.View);

        var response = await client.PutAsJsonAsync(
            "/api/v1/settings",
            CreateRequest("LensFlow"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task RemoveSettingsAsync()
    {
        await _factory.ExecuteDbContextAsync(async dbContext =>
        {
            var settings = await dbContext.GeneralSettings.ToListAsync();
            dbContext.GeneralSettings.RemoveRange(settings);
            await dbContext.SaveChangesAsync();
        });
    }

    private static UpdateGeneralSettingsRequest CreateRequest(
        string companyName)
    {
        return new UpdateGeneralSettingsRequest(
            companyName,
            "LensFlow Legal",
            "ABC123",
            "America/Mexico_City",
            "MXN",
            "es-MX");
    }
}
