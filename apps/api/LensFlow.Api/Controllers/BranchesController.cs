using LensFlow.Api.Contracts.Branches;
using LensFlow.Application.Common.Authorization;
using LensFlow.Domain.Configuration;
using LensFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.Api.Controllers;

[ApiController]
[Route("api/v1/branches")]
public sealed class BranchesController : ControllerBase
{
    private readonly LensFlowDbContext _dbContext;

    public BranchesController(LensFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [Authorize(Policy = Permissions.Branches.View)]
    public async Task<ActionResult<IEnumerable<BranchResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var branches = await _dbContext.Branches
            .AsNoTracking()
            .OrderBy(branch => branch.Name)
            .Select(branch => new BranchResponse(
                branch.Id,
                branch.Code,
                branch.Name,
                branch.Address,
                branch.City,
                branch.State,
                branch.IsActive,
                branch.CreatedAtUtc,
                branch.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(branches);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.Branches.View)]
    public async Task<ActionResult<BranchResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var branch = await _dbContext.Branches
            .AsNoTracking()
            .FirstOrDefaultAsync(
                branch => branch.Id == id,
                cancellationToken);

        if (branch is null)
        {
            return NotFound(new
            {
                code = "BRANCH_NOT_FOUND",
                message = "The requested branch was not found."
            });
        }

        return Ok(ToResponse(branch));
    }

    [HttpPost]
    [Authorize(Policy = Permissions.Branches.Manage)]
    public async Task<ActionResult<BranchResponse>> Create(
        CreateBranchRequest request,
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

        var code = request.Code.Trim().ToUpperInvariant();

        var codeExists = await _dbContext.Branches
            .AnyAsync(
                branch => branch.Code == code,
                cancellationToken);

        if (codeExists)
        {
            return Conflict(new
            {
                code = "BRANCH_CODE_ALREADY_EXISTS",
                message = "A branch with this code already exists."
            });
        }

        var branch = new Branch
        {
            Id = Guid.NewGuid(),
            Code = code,
            Name = request.Name.Trim(),
            Address = Clean(request.Address),
            City = Clean(request.City),
            State = Clean(request.State),
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        _dbContext.Branches.Add(branch);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Created(
            $"/api/v1/branches/{branch.Id}",
            ToResponse(branch));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.Branches.Manage)]
    public async Task<ActionResult<BranchResponse>> Update(
        Guid id,
        UpdateBranchRequest request,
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

        var branch = await _dbContext.Branches
            .FirstOrDefaultAsync(
                branch => branch.Id == id,
                cancellationToken);

        if (branch is null)
        {
            return NotFound(new
            {
                code = "BRANCH_NOT_FOUND",
                message = "The requested branch was not found."
            });
        }

        var code = request.Code.Trim().ToUpperInvariant();

        var duplicateCode = await _dbContext.Branches
            .AnyAsync(
                other =>
                    other.Id != id &&
                    other.Code == code,
                cancellationToken);

        if (duplicateCode)
        {
            return Conflict(new
            {
                code = "BRANCH_CODE_ALREADY_EXISTS",
                message = "A branch with this code already exists."
            });
        }

        branch.Code = code;
        branch.Name = request.Name.Trim();
        branch.Address = Clean(request.Address);
        branch.City = Clean(request.City);
        branch.State = Clean(request.State);
        branch.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(ToResponse(branch));
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = Permissions.Branches.Manage)]
    public async Task<ActionResult<BranchResponse>> UpdateStatus(
        Guid id,
        UpdateBranchStatusRequest request,
        CancellationToken cancellationToken)
    {
        var branch = await _dbContext.Branches
            .FirstOrDefaultAsync(
                branch => branch.Id == id,
                cancellationToken);

        if (branch is null)
        {
            return NotFound(new
            {
                code = "BRANCH_NOT_FOUND",
                message = "The requested branch was not found."
            });
        }

        branch.IsActive = request.IsActive;
        branch.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(ToResponse(branch));
    }

    private static BranchResponse ToResponse(Branch branch)
    {
        return new BranchResponse(
            branch.Id,
            branch.Code,
            branch.Name,
            branch.Address,
            branch.City,
            branch.State,
            branch.IsActive,
            branch.CreatedAtUtc,
            branch.UpdatedAtUtc);
    }

    private static string? Clean(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }
}