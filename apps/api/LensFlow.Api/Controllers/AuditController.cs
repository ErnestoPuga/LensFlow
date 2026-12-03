using LensFlow.Api.Contracts.Audit;
using LensFlow.Application.Common.Authorization;
using LensFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.Api.Controllers;

[ApiController]
[Route("api/v1/audit")]
public sealed class AuditController : ControllerBase
{
    private readonly LensFlowDbContext _dbContext;

    public AuditController(
        LensFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [Authorize(Policy = Permissions.Audit.View)]
    public async Task<ActionResult<IEnumerable<AuditLogResponse>>> Get(
        string? entityName,
        Guid? userId,
        int take = 100,
        CancellationToken cancellationToken = default)
    {
        take = Math.Clamp(take, 1, 200);

        var query = _dbContext.AuditLogs
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(entityName))
        {
            query = query.Where(audit =>
                audit.EntityName == entityName);
        }

        if (userId.HasValue)
        {
            query = query.Where(audit =>
                audit.UserId == userId.Value);
        }

        var logs = await query
            .OrderByDescending(audit =>
                audit.CreatedAtUtc)
            .Take(take)
            .Select(audit =>
                new AuditLogResponse(
                    audit.Id,
                    audit.UserId,
                    audit.UserEmail,
                    audit.Action,
                    audit.EntityName,
                    audit.EntityId,
                    audit.OldValues,
                    audit.NewValues,
                    audit.IpAddress,
                    audit.CorrelationId,
                    audit.HttpMethod,
                    audit.RequestPath,
                    audit.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(logs);
    }
}