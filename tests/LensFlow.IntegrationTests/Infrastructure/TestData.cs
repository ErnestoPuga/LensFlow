using LensFlow.Domain.Configuration;
using LensFlow.Domain.Sales;

namespace LensFlow.IntegrationTests.Infrastructure;

internal static class TestData
{
    public static Branch CreateBranch(
        bool isActive = true,
        string? code = null)
    {
        return new Branch
        {
            Id = Guid.NewGuid(),
            Code = code ?? $"B-{Guid.NewGuid():N}"[..12],
            Name = $"Branch {Guid.NewGuid():N}",
            IsActive = isActive,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public static Warehouse CreateWarehouse(
        Guid branchId,
        string? code = null)
    {
        return new Warehouse
        {
            Id = Guid.NewGuid(),
            BranchId = branchId,
            Code = code ?? $"W-{Guid.NewGuid():N}"[..12],
            Name = $"Warehouse {Guid.NewGuid():N}",
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public static OpticalCustomer CreateOpticalCustomer(
        bool isActive = true,
        string? code = null)
    {
        return new OpticalCustomer
        {
            Id = Guid.NewGuid(),
            Code = code ?? $"C-{Guid.NewGuid():N}"[..12],
            TradeName = $"Optica {Guid.NewGuid():N}",
            LegalName = "Optica de Prueba S.A. de C.V.",
            TaxId = "XAXX010101000",
            ContactName = "Contacto Prueba",
            Phone = "4771234567",
            Email = $"optica-{Guid.NewGuid():N}@lensflow.test",
            Address = "Direccion de prueba",
            City = "Leon",
            State = "Guanajuato",
            PostalCode = "37000",
            IsActive = isActive,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public static Patient CreatePatient(
        Guid opticalCustomerId,
        bool isActive = true)
    {
        return new Patient
        {
            Id = Guid.NewGuid(),
            OpticalCustomerId = opticalCustomerId,
            FirstName = "Paciente",
            LastName = $"Prueba-{Guid.NewGuid():N}",
            SecondLastName = "LensFlow",
            BirthDate = new DateOnly(1995, 5, 15),
            Phone = "4771234567",
            Email = $"patient-{Guid.NewGuid():N}@lensflow.test",
            Notes = "Paciente de prueba",
            IsActive = isActive,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public static CommercialCondition CreateCommercialCondition(
        Guid opticalCustomerId,
        bool isActive = true,
        decimal discountPercent = 10m,
        bool creditEnabled = true,
        int creditDays = 30,
        decimal creditLimit = 50000m)
    {
        return new CommercialCondition
        {
            Id = Guid.NewGuid(),
            OpticalCustomerId = opticalCustomerId,
            DiscountPercent = discountPercent,
            CreditEnabled = creditEnabled,
            CreditDays = creditEnabled ? creditDays : 0,
            CreditLimit = creditEnabled ? creditLimit : 0m,
            Notes = "Condiciones comerciales de prueba",
            IsActive = isActive,
            CreatedAtUtc = DateTime.UtcNow
        };
    }
}
