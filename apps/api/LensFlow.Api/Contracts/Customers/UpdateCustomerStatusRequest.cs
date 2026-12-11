namespace LensFlow.Api.Contracts.Customers;

public sealed record UpdateCustomerStatusRequest(
    bool IsActive);