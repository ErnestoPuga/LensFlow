namespace LensFlow.Domain.Auditing;

public sealed class AuditLog
{
    public Guid Id { get; set; }

    public Guid? UserId { get; set; }

    public string? UserEmail { get; set; }

    public string Action { get; set; } = string.Empty;

    public string EntityName { get; set; } = string.Empty;

    public string? EntityId { get; set; }

    public string? OldValues { get; set; }

    public string? NewValues { get; set; }

    public string? IpAddress { get; set; }

    public string? CorrelationId { get; set; }

    public string? HttpMethod { get; set; }

    public string? RequestPath { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}