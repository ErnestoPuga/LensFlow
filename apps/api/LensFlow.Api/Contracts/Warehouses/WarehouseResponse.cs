namespace LensFlow.Api.Contracts.Warehouses;

public sealed record WarehouseResponse(
    Guid Id,
    Guid BranchId,
    string BranchName,
    string Code,
    string Name,
    string? Description,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);