using System.Net;
using System.Net.Http.Json;
using LensFlow.Api.Contracts.Patients;
using LensFlow.Application.Common.Authorization;
using LensFlow.Domain.Sales;
using LensFlow.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.IntegrationTests;

public sealed class PatientsTests
    : IClassFixture<LensFlowWebApplicationFactory>
{
    private readonly LensFlowWebApplicationFactory _factory;

    public PatientsTests(
        LensFlowWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetAll_WithPatientsView_ReturnsPatients()
    {
        var customer = await SeedCustomerAsync();
        var patient = await SeedPatientAsync(customer.Id);

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Patients.View);

        var response = await client.GetAsync(
            "/api/v1/patients");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var patients = await response.Content
            .ReadFromJsonAsync<PatientResponse[]>();

        Assert.NotNull(patients);

        Assert.Contains(
            patients,
            item => item.Id == patient.Id);
    }

    [Fact]
    public async Task GetById_WithPatientsView_ReturnsPatient()
    {
        var customer = await SeedCustomerAsync();
        var patient = await SeedPatientAsync(customer.Id);

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Patients.View);

        var response = await client.GetAsync(
            $"/api/v1/patients/{patient.Id}");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<PatientResponse>();

        Assert.NotNull(result);
        Assert.Equal(patient.Id, result.Id);
        Assert.Equal(customer.Id, result.OpticalCustomerId);
        Assert.Equal(customer.Code, result.OpticalCustomerCode);
        Assert.Equal(
            customer.TradeName,
            result.OpticalCustomerTradeName);
    }

    [Fact]
    public async Task Create_WithPatientsManage_CreatesActivePatient()
    {
        var customer = await SeedCustomerAsync();

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Patients.Manage);

        var request = CreateRequest(customer.Id);

        var response = await client.PostAsJsonAsync(
            "/api/v1/patients",
            request);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var patient = await response.Content
            .ReadFromJsonAsync<PatientResponse>();

        Assert.NotNull(patient);

        Assert.Equal(
            customer.Id,
            patient.OpticalCustomerId);

        Assert.Equal(
            request.FirstName,
            patient.FirstName);

        Assert.True(patient.IsActive);
    }

    [Fact]
    public async Task Create_WithUnknownCustomer_ReturnsBadRequest()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Patients.Manage);

        var request =
            CreateRequest(Guid.NewGuid());

        var response = await client.PostAsJsonAsync(
            "/api/v1/patients",
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            "CUSTOMER_NOT_FOUND",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Create_WithInactiveCustomer_ReturnsBadRequest()
    {
        var customer =
            await SeedCustomerAsync(
                isActive: false);

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Patients.Manage);

        var response = await client.PostAsJsonAsync(
            "/api/v1/patients",
            CreateRequest(customer.Id));

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            "CUSTOMER_INACTIVE",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Create_WithInvalidEmail_ReturnsBadRequest()
    {
        var customer = await SeedCustomerAsync();

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Patients.Manage);

        var request =
            CreateRequest(customer.Id) with
            {
                Email = "correo-invalido"
            };

        var response = await client.PostAsJsonAsync(
            "/api/v1/patients",
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            "INVALID_EMAIL",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Create_WithFutureBirthDate_ReturnsBadRequest()
    {
        var customer = await SeedCustomerAsync();

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Patients.Manage);

        var request =
            CreateRequest(customer.Id) with
            {
                BirthDate =
                    DateOnly.FromDateTime(
                        DateTime.UtcNow.AddDays(1))
            };

        var response = await client.PostAsJsonAsync(
            "/api/v1/patients",
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            "INVALID_BIRTH_DATE",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Update_WithPatientsManage_ChangesPatient()
    {
        var customer = await SeedCustomerAsync();
        var patient = await SeedPatientAsync(customer.Id);

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Patients.Manage);

        var request = new UpdatePatientRequest(
            customer.Id,
            "Ernesto",
            "Puga",
            "Araujo",
            new DateOnly(1998, 10, 20),
            "4777654321",
            "ERNESTO@EXAMPLE.COM",
            "Paciente actualizado");

        var response = await client.PutAsJsonAsync(
            $"/api/v1/patients/{patient.Id}",
            request);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<PatientResponse>();

        Assert.NotNull(result);
        Assert.Equal("Ernesto", result.FirstName);
        Assert.Equal("Puga", result.LastName);
        Assert.Equal(
            "ernesto@example.com",
            result.Email);
        Assert.Equal(
            "Paciente actualizado",
            result.Notes);
    }

    [Fact]
    public async Task Update_CanMovePatientToAnotherActiveCustomer()
    {
        var firstCustomer =
            await SeedCustomerAsync();

        var secondCustomer =
            await SeedCustomerAsync();

        var patient =
            await SeedPatientAsync(
                firstCustomer.Id);

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Patients.Manage);

        var request = new UpdatePatientRequest(
            secondCustomer.Id,
            patient.FirstName,
            patient.LastName,
            patient.SecondLastName,
            patient.BirthDate,
            patient.Phone,
            patient.Email,
            patient.Notes);

        var response = await client.PutAsJsonAsync(
            $"/api/v1/patients/{patient.Id}",
            request);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<PatientResponse>();

        Assert.NotNull(result);

        Assert.Equal(
            secondCustomer.Id,
            result.OpticalCustomerId);

        Assert.Equal(
            secondCustomer.TradeName,
            result.OpticalCustomerTradeName);
    }

    [Fact]
    public async Task Update_CannotMovePatientToInactiveCustomer()
    {
        var activeCustomer =
            await SeedCustomerAsync();

        var inactiveCustomer =
            await SeedCustomerAsync(
                isActive: false);

        var patient =
            await SeedPatientAsync(
                activeCustomer.Id);

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Patients.Manage);

        var request = new UpdatePatientRequest(
            inactiveCustomer.Id,
            patient.FirstName,
            patient.LastName,
            patient.SecondLastName,
            patient.BirthDate,
            patient.Phone,
            patient.Email,
            patient.Notes);

        var response = await client.PutAsJsonAsync(
            $"/api/v1/patients/{patient.Id}",
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            "CUSTOMER_INACTIVE",
            await response.ReadErrorCodeAsync());
    }

    [Fact]
    public async Task Update_CanEditPatientWhenCurrentCustomerIsInactive()
    {
        var customer =
            await SeedCustomerAsync(
                isActive: false);

        var patient =
            await SeedPatientAsync(
                customer.Id);

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Patients.Manage);

        var request = new UpdatePatientRequest(
            customer.Id,
            "Paciente",
            "Actualizado",
            patient.SecondLastName,
            patient.BirthDate,
            patient.Phone,
            patient.Email,
            "Editado aunque la optica esta inactiva");

        var response = await client.PutAsJsonAsync(
            $"/api/v1/patients/{patient.Id}",
            request);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<PatientResponse>();

        Assert.NotNull(result);
        Assert.Equal(
            "Actualizado",
            result.LastName);
    }

    [Fact]
    public async Task UpdateStatus_CanDeactivateAndReactivatePatient()
    {
        var customer = await SeedCustomerAsync();
        var patient = await SeedPatientAsync(customer.Id);

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Patients.Manage);

        var deactivateResponse =
            await client.PatchAsJsonAsync(
                $"/api/v1/patients/{patient.Id}/status",
                new UpdatePatientStatusRequest(false));

        Assert.Equal(
            HttpStatusCode.OK,
            deactivateResponse.StatusCode);

        var deactivated =
            await deactivateResponse.Content
                .ReadFromJsonAsync<PatientResponse>();

        Assert.NotNull(deactivated);
        Assert.False(deactivated.IsActive);

        var reactivateResponse =
            await client.PatchAsJsonAsync(
                $"/api/v1/patients/{patient.Id}/status",
                new UpdatePatientStatusRequest(true));

        Assert.Equal(
            HttpStatusCode.OK,
            reactivateResponse.StatusCode);

        var reactivated =
            await reactivateResponse.Content
                .ReadFromJsonAsync<PatientResponse>();

        Assert.NotNull(reactivated);
        Assert.True(reactivated.IsActive);
    }

    [Fact]
    public async Task GetAll_WithoutPatientsView_ReturnsForbidden()
    {
        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Patients.Manage);

        var response = await client.GetAsync(
            "/api/v1/patients");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task Create_WithoutPatientsManage_ReturnsForbidden()
    {
        var customer = await SeedCustomerAsync();

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Patients.View);

        var response = await client.PostAsJsonAsync(
            "/api/v1/patients",
            CreateRequest(customer.Id));

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task Update_CreatesAuditLogForPatient()
    {
        var customer = await SeedCustomerAsync();
        var patient = await SeedPatientAsync(customer.Id);

        using var client = await _factory
            .CreateClientWithPermissionsAsync(
                Permissions.Patients.Manage);

        var request = new UpdatePatientRequest(
            customer.Id,
            "Paciente",
            "Auditado",
            patient.SecondLastName,
            patient.BirthDate,
            patient.Phone,
            patient.Email,
            patient.Notes);

        var response = await client.PutAsJsonAsync(
            $"/api/v1/patients/{patient.Id}",
            request);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var audit = await _factory
            .ExecuteDbContextAsync(
                dbContext =>
                    dbContext.AuditLogs
                        .AsNoTracking()
                        .SingleAsync(log =>
                            log.EntityName ==
                                nameof(Patient) &&
                            log.EntityId ==
                                patient.Id.ToString() &&
                            log.Action ==
                                "MODIFIED"));

        Assert.Equal(
            "PUT",
            audit.HttpMethod);

        Assert.Equal(
            $"/api/v1/patients/{patient.Id}",
            audit.RequestPath);

        Assert.NotNull(audit.UserId);

        Assert.False(
            string.IsNullOrWhiteSpace(
                audit.CorrelationId));
    }

    private async Task<OpticalCustomer>
        SeedCustomerAsync(
            bool isActive = true)
    {
        var customer =
            TestData.CreateOpticalCustomer(
                isActive);

        await _factory.ExecuteDbContextAsync(
            async dbContext =>
            {
                dbContext.OpticalCustomers
                    .Add(customer);

                await dbContext
                    .SaveChangesAsync();
            });

        return customer;
    }

    private async Task<Patient>
        SeedPatientAsync(
            Guid customerId)
    {
        var patient =
            TestData.CreatePatient(
                customerId);

        await _factory.ExecuteDbContextAsync(
            async dbContext =>
            {
                dbContext.Patients.Add(patient);

                await dbContext
                    .SaveChangesAsync();
            });

        return patient;
    }

    private static CreatePatientRequest
        CreateRequest(
            Guid customerId)
    {
        var suffix =
            Guid.NewGuid().ToString("N");

        return new CreatePatientRequest(
            customerId,
            $"Paciente-{suffix[..6]}",
            "Prueba",
            "LensFlow",
            new DateOnly(1995, 5, 15),
            "4771234567",
            $"patient-{suffix}@lensflow.test",
            "Registro de prueba");
    }
}