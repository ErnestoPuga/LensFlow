namespace LensFlow.Api.Contracts.Users;

public sealed record UpdateUserRolesRequest(
    IReadOnlyCollection<Guid> RoleIds);