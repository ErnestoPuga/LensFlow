namespace LensFlow.Api.Contracts.Users;

public sealed record UserRolesResponse(
    Guid UserId,
    string Email,
    IReadOnlyCollection<UserRoleItemResponse> Roles);

public sealed record UserRoleItemResponse(
    Guid Id,
    string Name);