namespace LensFlow.Api.Contracts.Branches;

public sealed record CreateBranchRequest(
    string Code,
    string Name,
    string? Address,
    string? City,
    string? State);