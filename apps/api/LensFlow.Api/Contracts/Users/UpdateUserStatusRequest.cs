namespace LensFlow.Api.Contracts.Users;

public sealed record UpdateUserStatusRequest(
    bool IsActive);