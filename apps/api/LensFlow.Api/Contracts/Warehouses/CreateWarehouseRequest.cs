namespace LensFlow.Api.Contracts.Warehouses;

public sealed record CreateWarehouseRequest(
    Guid BranchId,
    string Code,
    string Name,
    string? Description);