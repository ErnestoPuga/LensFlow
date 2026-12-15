namespace LensFlow.Api.Contracts.Quotations;

public sealed record CreateQuotationRequest(
    Guid OpticalCustomerId,
    Guid? PatientId,
    DateOnly IssueDate,
    DateOnly ValidUntilDate,
    string? Notes,
    IReadOnlyCollection<QuotationItemRequest> Items);