namespace LensFlow.Api.Contracts.Warehouses;

public sealed record UpdateWarehouseRequest(
    string Code,
    string Name,
    string? Description);