namespace LensFlow.Api.Contracts.Users;

public sealed record UserListItemResponse(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    bool IsActive);