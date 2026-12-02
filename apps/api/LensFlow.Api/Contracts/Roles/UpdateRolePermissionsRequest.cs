namespace LensFlow.Api.Contracts.Roles;

public sealed record UpdateRolePermissionsRequest(
    IReadOnlyCollection<string> Permissions);