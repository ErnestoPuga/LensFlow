namespace LensFlow.Api.Contracts.Patients;

public sealed record UpdatePatientStatusRequest(
    bool IsActive);