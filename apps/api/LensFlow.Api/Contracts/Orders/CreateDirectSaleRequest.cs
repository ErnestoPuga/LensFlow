namespace LensFlow.Api.Contracts.Orders;

public sealed record CreateDirectSaleRequest(
    Guid OpticalCustomerId,
    Guid? PatientId,
    DateOnly OrderDate,
    string? Notes,
    ICollection<CreateDirectSaleItemRequest> Items);
