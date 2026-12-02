namespace LensFlow.Api.Contracts.Roles;

public sealed record RolePermissionsResponse(
    Guid Id,
    string Name,
    IReadOnlyCollection<string> Permissions);