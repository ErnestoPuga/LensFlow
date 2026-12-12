namespace LensFlow.Api.Contracts.Patients;

public sealed record PatientResponse(
    Guid Id,
    Guid OpticalCustomerId,
    string OpticalCustomerCode,
    string OpticalCustomerTradeName,
    string FirstName,
    string LastName,
    string? SecondLastName,
    DateOnly? BirthDate,
    string? Phone,
    string? Email,
    string? Notes,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);