using System.Net.Mail;
using LensFlow.Api.Contracts.Patients;
using LensFlow.Application.Common.Authorization;
using LensFlow.Domain.Sales;
using LensFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.Api.Controllers;

[ApiController]
[Route("api/v1/patients")]
public sealed class PatientsController : ControllerBase
{
    private readonly LensFlowDbContext _dbContext;

    public PatientsController(
        LensFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [Authorize(Policy = Permissions.Patients.View)]
    public async Task<ActionResult<IEnumerable<PatientResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var patients = await _dbContext.Patients
            .AsNoTracking()
            .OrderBy(patient => patient.LastName)
            .ThenBy(patient => patient.FirstName)
            .Select(patient => new PatientResponse(
                patient.Id,
                patient.OpticalCustomerId,
                patient.OpticalCustomer.Code,
                patient.OpticalCustomer.TradeName,
                patient.FirstName,
                patient.LastName,
                patient.SecondLastName,
                patient.BirthDate,
                patient.Phone,
                patient.Email,
                patient.Notes,
                patient.IsActive,
                patient.CreatedAtUtc,
                patient.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(patients);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.Patients.View)]
    public async Task<ActionResult<PatientResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var patient = await _dbContext.Patients
            .AsNoTracking()
            .Include(patient => patient.OpticalCustomer)
            .FirstOrDefaultAsync(
                patient => patient.Id == id,
                cancellationToken);

        if (patient is null)
        {
            return NotFound(new
            {
                code = "PATIENT_NOT_FOUND",
                message = "The requested patient was not found."
            });
        }

        return Ok(ToResponse(patient));
    }

    [HttpPost]
    [Authorize(Policy = Permissions.Patients.Manage)]
    public async Task<ActionResult<PatientResponse>> Create(
        CreatePatientRequest request,
        CancellationToken cancellationToken)
    {
        var validationError = Validate(
            request.FirstName,
            request.LastName,
            request.Email,
            request.BirthDate);

        if (validationError is not null)
        {
            return BadRequest(validationError);
        }

        var customer = await _dbContext.OpticalCustomers
            .FirstOrDefaultAsync(
                customer =>
                    customer.Id == request.OpticalCustomerId,
                cancellationToken);

        if (customer is null)
        {
            return BadRequest(new
            {
                code = "CUSTOMER_NOT_FOUND",
                message = "The selected customer was not found."
            });
        }

        if (!customer.IsActive)
        {
            return BadRequest(new
            {
                code = "CUSTOMER_INACTIVE",
                message =
                    "Patients cannot be assigned to an inactive customer."
            });
        }

        var patient = new Patient
        {
            Id = Guid.NewGuid(),
            OpticalCustomerId = customer.Id,
            OpticalCustomer = customer,

            FirstName =
                request.FirstName.Trim(),

            LastName =
                request.LastName.Trim(),

            SecondLastName =
                Clean(request.SecondLastName),

            BirthDate =
                request.BirthDate,

            Phone =
                Clean(request.Phone),

            Email =
                CleanLower(request.Email),

            Notes =
                Clean(request.Notes),

            IsActive = true,

            CreatedAtUtc =
                DateTime.UtcNow
        };

        _dbContext.Patients.Add(patient);

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return Created(
            $"/api/v1/patients/{patient.Id}",
            ToResponse(patient));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.Patients.Manage)]
    public async Task<ActionResult<PatientResponse>> Update(
        Guid id,
        UpdatePatientRequest request,
        CancellationToken cancellationToken)
    {
        var validationError = Validate(
            request.FirstName,
            request.LastName,
            request.Email,
            request.BirthDate);

        if (validationError is not null)
        {
            return BadRequest(validationError);
        }

        var patient = await _dbContext.Patients
            .Include(patient => patient.OpticalCustomer)
            .FirstOrDefaultAsync(
                patient => patient.Id == id,
                cancellationToken);

        if (patient is null)
        {
            return NotFound(new
            {
                code = "PATIENT_NOT_FOUND",
                message = "The requested patient was not found."
            });
        }

        if (patient.OpticalCustomerId !=
            request.OpticalCustomerId)
        {
            var newCustomer =
                await _dbContext.OpticalCustomers
                    .FirstOrDefaultAsync(
                        customer =>
                            customer.Id ==
                            request.OpticalCustomerId,
                        cancellationToken);

            if (newCustomer is null)
            {
                return BadRequest(new
                {
                    code = "CUSTOMER_NOT_FOUND",
                    message =
                        "The selected customer was not found."
                });
            }

            if (!newCustomer.IsActive)
            {
                return BadRequest(new
                {
                    code = "CUSTOMER_INACTIVE",
                    message =
                        "Patients cannot be moved to an inactive customer."
                });
            }

            patient.OpticalCustomerId =
                newCustomer.Id;

            patient.OpticalCustomer =
                newCustomer;
        }

        patient.FirstName =
            request.FirstName.Trim();

        patient.LastName =
            request.LastName.Trim();

        patient.SecondLastName =
            Clean(request.SecondLastName);

        patient.BirthDate =
            request.BirthDate;

        patient.Phone =
            Clean(request.Phone);

        patient.Email =
            CleanLower(request.Email);

        patient.Notes =
            Clean(request.Notes);

        patient.UpdatedAtUtc =
            DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return Ok(ToResponse(patient));
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = Permissions.Patients.Manage)]
    public async Task<ActionResult<PatientResponse>> UpdateStatus(
        Guid id,
        UpdatePatientStatusRequest request,
        CancellationToken cancellationToken)
    {
        var patient = await _dbContext.Patients
            .Include(patient => patient.OpticalCustomer)
            .FirstOrDefaultAsync(
                patient => patient.Id == id,
                cancellationToken);

        if (patient is null)
        {
            return NotFound(new
            {
                code = "PATIENT_NOT_FOUND",
                message = "The requested patient was not found."
            });
        }

        patient.IsActive =
            request.IsActive;

        patient.UpdatedAtUtc =
            DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return Ok(ToResponse(patient));
    }

    private static PatientResponse ToResponse(
        Patient patient)
    {
        return new PatientResponse(
            patient.Id,
            patient.OpticalCustomerId,
            patient.OpticalCustomer.Code,
            patient.OpticalCustomer.TradeName,
            patient.FirstName,
            patient.LastName,
            patient.SecondLastName,
            patient.BirthDate,
            patient.Phone,
            patient.Email,
            patient.Notes,
            patient.IsActive,
            patient.CreatedAtUtc,
            patient.UpdatedAtUtc);
    }

    private static object? Validate(
        string? firstName,
        string? lastName,
        string? email,
        DateOnly? birthDate)
    {
        if (string.IsNullOrWhiteSpace(firstName) ||
            string.IsNullOrWhiteSpace(lastName))
        {
            return new
            {
                code = "INVALID_REQUEST",
                message =
                    "First name and last name are required."
            };
        }

        if (firstName.Trim().Length > 100 ||
            lastName.Trim().Length > 100)
        {
            return new
            {
                code = "INVALID_NAME",
                message =
                    "Patient names cannot exceed 100 characters."
            };
        }

        if (!string.IsNullOrWhiteSpace(email) &&
            !MailAddress.TryCreate(
                email.Trim(),
                out _))
        {
            return new
            {
                code = "INVALID_EMAIL",
                message =
                    "Email address is not valid."
            };
        }

        if (birthDate.HasValue &&
            birthDate.Value >
            DateOnly.FromDateTime(DateTime.UtcNow))
        {
            return new
            {
                code = "INVALID_BIRTH_DATE",
                message =
                    "Birth date cannot be in the future."
            };
        }

        return null;
    }

    private static string? Clean(
        string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static string? CleanLower(
        string? value)
    {
        var clean = Clean(value);

        return clean?.ToLowerInvariant();
    }
}