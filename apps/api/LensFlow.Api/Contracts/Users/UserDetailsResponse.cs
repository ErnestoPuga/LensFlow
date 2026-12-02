namespace LensFlow.Api.Contracts.Users;

public sealed record UserDetailsResponse(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    bool IsActive,
    bool EmailConfirmed,
    DateTime CreatedAtUtc,
    IReadOnlyCollection<string> Roles);