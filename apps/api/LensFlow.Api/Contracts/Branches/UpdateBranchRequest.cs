namespace LensFlow.Api.Contracts.Branches;

public sealed record UpdateBranchRequest(
    string Code,
    string Name,
    string? Address,
    string? City,
    string? State);