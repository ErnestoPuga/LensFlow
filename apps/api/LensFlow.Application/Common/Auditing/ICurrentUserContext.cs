namespace LensFlow.Application.Common.Auditing;

public interface ICurrentUserContext
{
    Guid? UserId { get; }

    string? Email { get; }

    string? IpAddress { get; }

    string? CorrelationId { get; }

    string? HttpMethod { get; }

    string? RequestPath { get; }
}