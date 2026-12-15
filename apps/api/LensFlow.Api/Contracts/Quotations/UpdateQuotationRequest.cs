namespace LensFlow.Api.Contracts.Quotations;

public sealed record UpdateQuotationRequest(
    Guid OpticalCustomerId,
    Guid? PatientId,
    DateOnly IssueDate,
    DateOnly ValidUntilDate,
    string? Notes,
    IReadOnlyCollection<QuotationItemRequest> Items);