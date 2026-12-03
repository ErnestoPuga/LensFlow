using System.Security.Claims;
using LensFlow.Application.Common.Auditing;
using Microsoft.AspNetCore.Http;

namespace LensFlow.Infrastructure.Auditing;

public sealed class HttpCurrentUserContext
    : ICurrentUserContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpCurrentUserContext(
        IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private HttpContext? HttpContext =>
        _httpContextAccessor.HttpContext;

    public Guid? UserId
    {
        get
        {
            var value = HttpContext?.User
                .FindFirstValue(ClaimTypes.NameIdentifier);

            return Guid.TryParse(value, out var id)
                ? id
                : null;
        }
    }

    public string? Email =>
        HttpContext?.User
            .FindFirstValue(ClaimTypes.Email);

    public string? IpAddress =>
        HttpContext?.Connection
            .RemoteIpAddress?
            .ToString();

    public string? CorrelationId =>
        HttpContext?.TraceIdentifier;

    public string? HttpMethod =>
        HttpContext?.Request.Method;

    public string? RequestPath =>
        HttpContext?.Request.Path.Value;
}