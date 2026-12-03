using LensFlow.Api.Contracts.Settings;
using LensFlow.Application.Common.Authorization;
using LensFlow.Domain.Configuration;
using LensFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.Api.Controllers;

[ApiController]
[Route("api/v1/settings")]
public sealed class SettingsController : ControllerBase
{
    private const int SettingsId = 1;

    private readonly LensFlowDbContext _dbContext;

    public SettingsController(
        LensFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [Authorize(Policy = Permissions.Settings.View)]
    public async Task<ActionResult<GeneralSettingsResponse>> Get(
        CancellationToken cancellationToken)
    {
        var settings = await _dbContext.GeneralSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(
                item => item.Id == SettingsId,
                cancellationToken);

        if (settings is null)
        {
            return Ok(new GeneralSettingsResponse(
                "Lens Art",
                null,
                null,
                "America/Mexico_City",
                "MXN",
                "es-MX",
                null));
        }

        return Ok(ToResponse(settings));
    }

    [HttpPut]
    [Authorize(Policy = Permissions.Settings.Manage)]
    public async Task<ActionResult<GeneralSettingsResponse>> Update(
        UpdateGeneralSettingsRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.CompanyName) ||
            string.IsNullOrWhiteSpace(request.TimeZone) ||
            string.IsNullOrWhiteSpace(request.CurrencyCode) ||
            string.IsNullOrWhiteSpace(request.Locale))
        {
            return BadRequest(new
            {
                code = "INVALID_REQUEST",
                message =
                    "Company name, time zone, currency and locale are required."
            });
        }

        var currencyCode =
            request.CurrencyCode.Trim().ToUpperInvariant();

        if (currencyCode.Length != 3)
        {
            return BadRequest(new
            {
                code = "INVALID_CURRENCY",
                message =
                    "Currency code must contain exactly 3 characters."
            });
        }

        var settings = await _dbContext.GeneralSettings
            .FirstOrDefaultAsync(
                item => item.Id == SettingsId,
                cancellationToken);

        if (settings is null)
        {
            settings = new GeneralSettings
            {
                Id = SettingsId,
                CreatedAtUtc = DateTime.UtcNow
            };

            _dbContext.GeneralSettings.Add(settings);
        }

        settings.CompanyName =
            request.CompanyName.Trim();

        settings.LegalName =
            Clean(request.LegalName);

        settings.TaxId =
            Clean(request.TaxId)?.ToUpperInvariant();

        settings.TimeZone =
            request.TimeZone.Trim();

        settings.CurrencyCode =
            currencyCode;

        settings.Locale =
            request.Locale.Trim();

        settings.UpdatedAtUtc =
            DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return Ok(ToResponse(settings));
    }

    private static GeneralSettingsResponse ToResponse(
        GeneralSettings settings)
    {
        return new GeneralSettingsResponse(
            settings.CompanyName,
            settings.LegalName,
            settings.TaxId,
            settings.TimeZone,
            settings.CurrencyCode,
            settings.Locale,
            settings.UpdatedAtUtc);
    }

    private static string? Clean(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }
}