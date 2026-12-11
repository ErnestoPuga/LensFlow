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
}
