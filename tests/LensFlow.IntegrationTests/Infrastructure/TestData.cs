using LensFlow.Domain.Configuration;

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
}
