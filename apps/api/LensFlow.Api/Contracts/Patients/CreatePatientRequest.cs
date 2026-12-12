namespace LensFlow.Api.Contracts.Patients;

public sealed record CreatePatientRequest(
    Guid OpticalCustomerId,
    string FirstName,
    string LastName,
    string? SecondLastName,
    DateOnly? BirthDate,
    string? Phone,
    string? Email,
    string? Notes);