using LensFlow.Api.Contracts.Warehouses;
using LensFlow.Application.Common.Authorization;
using LensFlow.Domain.Configuration;
using LensFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.Api.Controllers;

[ApiController]
[Route("api/v1/warehouses")]
public sealed class WarehousesController : ControllerBase
{
    private readonly LensFlowDbContext _dbContext;

    public WarehousesController(LensFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [Authorize(Policy = Permissions.Warehouses.View)]
    public async Task<ActionResult<IEnumerable<WarehouseResponse>>> GetAll(
        Guid? branchId,
        CancellationToken cancellationToken)
    {
        var query =
            from warehouse in _dbContext.Warehouses.AsNoTracking()
            join branch in _dbContext.Branches.AsNoTracking()
                on warehouse.BranchId equals branch.Id
            select new
            {
                Warehouse = warehouse,
                BranchName = branch.Name
            };

        if (branchId.HasValue)
        {
            query = query.Where(item =>
                item.Warehouse.BranchId == branchId.Value);
        }

        var warehouses = await query
            .OrderBy(item => item.BranchName)
            .ThenBy(item => item.Warehouse.Name)
            .Select(item => new WarehouseResponse(
                item.Warehouse.Id,
                item.Warehouse.BranchId,
                item.BranchName,
                item.Warehouse.Code,
                item.Warehouse.Name,
                item.Warehouse.Description,
                item.Warehouse.IsActive,
                item.Warehouse.CreatedAtUtc,
                item.Warehouse.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(warehouses);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.Warehouses.View)]
    public async Task<ActionResult<WarehouseResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var warehouse = await (
            from w in _dbContext.Warehouses.AsNoTracking()
            join b in _dbContext.Branches.AsNoTracking()
                on w.BranchId equals b.Id
            where w.Id == id
            select new WarehouseResponse(
                w.Id,
                w.BranchId,
                b.Name,
                w.Code,
                w.Name,
                w.Description,
                w.IsActive,
                w.CreatedAtUtc,
                w.UpdatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);

        if (warehouse is null)
        {
            return NotFound(new
            {
                code = "WAREHOUSE_NOT_FOUND",
                message = "The requested warehouse was not found."
            });
        }

        return Ok(warehouse);
    }

    [HttpPost]
    [Authorize(Policy = Permissions.Warehouses.Manage)]
    public async Task<ActionResult<WarehouseResponse>> Create(
        CreateWarehouseRequest request,
        CancellationToken cancellationToken)
    {
        if (request.BranchId == Guid.Empty ||
            string.IsNullOrWhiteSpace(request.Code) ||
            string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new
            {
                code = "INVALID_REQUEST",
                message = "Branch, code and name are required."
            });
        }

        var branch = await _dbContext.Branches
            .AsNoTracking()
            .FirstOrDefaultAsync(
                branch => branch.Id == request.BranchId,
                cancellationToken);

        if (branch is null)
        {
            return BadRequest(new
            {
                code = "INVALID_BRANCH",
                message = "The selected branch does not exist."
            });
        }

        if (!branch.IsActive)
        {
            return Conflict(new
            {
                code = "BRANCH_INACTIVE",
                message = "Warehouses cannot be created for an inactive branch."
            });
        }

        var code = request.Code.Trim().ToUpperInvariant();

        var duplicate = await _dbContext.Warehouses
            .AnyAsync(
                warehouse =>
                    warehouse.BranchId == request.BranchId &&
                    warehouse.Code == code,
                cancellationToken);

        if (duplicate)
        {
            return Conflict(new
            {
                code = "WAREHOUSE_CODE_ALREADY_EXISTS",
                message =
                    "A warehouse with this code already exists in the branch."
            });
        }

        var warehouse = new Warehouse
        {
            Id = Guid.NewGuid(),
            BranchId = request.BranchId,
            Code = code,
            Name = request.Name.Trim(),
            Description = Clean(request.Description),
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        _dbContext.Warehouses.Add(warehouse);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Created(
            $"/api/v1/warehouses/{warehouse.Id}",
            new WarehouseResponse(
                warehouse.Id,
                warehouse.BranchId,
                branch.Name,
                warehouse.Code,
                warehouse.Name,
                warehouse.Description,
                warehouse.IsActive,
                warehouse.CreatedAtUtc,
                warehouse.UpdatedAtUtc));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.Warehouses.Manage)]
    public async Task<ActionResult<WarehouseResponse>> Update(
        Guid id,
        UpdateWarehouseRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Code) ||
            string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new
            {
                code = "INVALID_REQUEST",
                message = "Code and name are required."
            });
        }

        var warehouse = await _dbContext.Warehouses
            .FirstOrDefaultAsync(
                warehouse => warehouse.Id == id,
                cancellationToken);

        if (warehouse is null)
        {
            return NotFound(new
            {
                code = "WAREHOUSE_NOT_FOUND",
                message = "The requested warehouse was not found."
            });
        }

        var code = request.Code.Trim().ToUpperInvariant();

        var duplicate = await _dbContext.Warehouses
            .AnyAsync(
                other =>
                    other.Id != id &&
                    other.BranchId == warehouse.BranchId &&
                    other.Code == code,
                cancellationToken);

        if (duplicate)
        {
            return Conflict(new
            {
                code = "WAREHOUSE_CODE_ALREADY_EXISTS",
                message =
                    "A warehouse with this code already exists in the branch."
            });
        }

        warehouse.Code = code;
        warehouse.Name = request.Name.Trim();
        warehouse.Description = Clean(request.Description);
        warehouse.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        var branchName = await _dbContext.Branches
            .Where(branch => branch.Id == warehouse.BranchId)
            .Select(branch => branch.Name)
            .FirstAsync(cancellationToken);

        return Ok(new WarehouseResponse(
            warehouse.Id,
            warehouse.BranchId,
            branchName,
            warehouse.Code,
            warehouse.Name,
            warehouse.Description,
            warehouse.IsActive,
            warehouse.CreatedAtUtc,
            warehouse.UpdatedAtUtc));
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = Permissions.Warehouses.Manage)]
    public async Task<ActionResult<WarehouseResponse>> UpdateStatus(
        Guid id,
        UpdateWarehouseStatusRequest request,
        CancellationToken cancellationToken)
    {
        var warehouse = await _dbContext.Warehouses
            .FirstOrDefaultAsync(
                warehouse => warehouse.Id == id,
                cancellationToken);

        if (warehouse is null)
        {
            return NotFound(new
            {
                code = "WAREHOUSE_NOT_FOUND",
                message = "The requested warehouse was not found."
            });
        }

        warehouse.IsActive = request.IsActive;
        warehouse.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        var branchName = await _dbContext.Branches
            .Where(branch => branch.Id == warehouse.BranchId)
            .Select(branch => branch.Name)
            .FirstAsync(cancellationToken);

        return Ok(new WarehouseResponse(
            warehouse.Id,
            warehouse.BranchId,
            branchName,
            warehouse.Code,
            warehouse.Name,
            warehouse.Description,
            warehouse.IsActive,
            warehouse.CreatedAtUtc,
            warehouse.UpdatedAtUtc));
    }

    private static string? Clean(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }
}