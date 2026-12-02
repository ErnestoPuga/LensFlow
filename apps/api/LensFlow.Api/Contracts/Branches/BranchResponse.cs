namespace LensFlow.Api.Contracts.Branches;

public sealed record BranchResponse(
    Guid Id,
    string Code,
    string Name,
    string? Address,
    string? City,
    string? State,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);