namespace LensFlow.Api.Contracts.Audit;

public sealed record AuditLogResponse(
    Guid Id,
    Guid? UserId,
    string? UserEmail,
    string Action,
    string EntityName,
    string? EntityId,
    string? OldValues,
    string? NewValues,
    string? IpAddress,
    string? CorrelationId,
    string? HttpMethod,
    string? RequestPath,
    DateTime CreatedAtUtc);