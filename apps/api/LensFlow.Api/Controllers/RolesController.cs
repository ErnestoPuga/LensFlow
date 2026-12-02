using LensFlow.Api.Contracts.Roles;
using LensFlow.Application.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using LensFlow.Infrastructure.Persistence;

namespace LensFlow.Api.Controllers;

[ApiController]
[Route("api/v1/roles")]
public sealed class RolesController : ControllerBase
{
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly LensFlowDbContext _dbContext;

    public RolesController(
        RoleManager<IdentityRole<Guid>> roleManager,
        LensFlowDbContext dbContext)
    {
        _roleManager = roleManager;
        _dbContext = dbContext;
    }

    [HttpGet]
    [Authorize(Policy = Permissions.Roles.View)]
    public async Task<ActionResult<IEnumerable<RoleListItemResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var roles = await _roleManager.Roles
            .AsNoTracking()
            .OrderBy(role => role.Name)
            .Select(role => new RoleListItemResponse(
                role.Id,
                role.Name ?? string.Empty))
            .ToListAsync(cancellationToken);

        return Ok(roles);
    }

    [HttpGet("{id:guid}/permissions")]
    [Authorize(Policy = Permissions.Roles.View)]
    public async Task<ActionResult<RolePermissionsResponse>> GetPermissions(
        Guid id)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());

        if (role is null)
        {
            return NotFound(new
            {
                code = "ROLE_NOT_FOUND",
                message = "The requested role was not found."
            });
        }

        var claims = await _roleManager.GetClaimsAsync(role);

        var permissions = claims
            .Where(claim =>
                claim.Type == CustomClaimTypes.Permission)
            .Select(claim => claim.Value)
            .OrderBy(permission => permission)
            .ToArray();

        return Ok(new RolePermissionsResponse(
            role.Id,
            role.Name ?? string.Empty,
            permissions));
    }

    [HttpPut("{id:guid}/permissions")]
    [Authorize(Policy = Permissions.Roles.Manage)]
    public async Task<ActionResult<RolePermissionsResponse>> UpdatePermissions(
        Guid id,
        UpdateRolePermissionsRequest request,
        CancellationToken cancellationToken)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());

        if (role is null)
        {
            return NotFound(new
            {
                code = "ROLE_NOT_FOUND",
                message = "The requested role was not found."
            });
        }

        if (string.Equals(
            role.Name,
            "Administrator",
            StringComparison.OrdinalIgnoreCase))
        {
            return Conflict(new
            {
                code = "SYSTEM_ROLE_PROTECTED",
                message = "Administrator permissions cannot be modified."
            });
        }

        var requestedPermissions = (request.Permissions ??
            Array.Empty<string>())
            .Distinct(StringComparer.Ordinal)
            .OrderBy(permission => permission)
            .ToArray();

        var invalidPermissions = requestedPermissions
            .Where(permission =>
                !Permissions.All.Contains(
                    permission,
                    StringComparer.Ordinal))
            .ToArray();

        if (invalidPermissions.Length > 0)
        {
            return BadRequest(new
            {
                code = "INVALID_PERMISSIONS",
                message = "One or more permissions are invalid.",
                permissions = invalidPermissions
            });
        }

        var existingClaims =
            await _roleManager.GetClaimsAsync(role);

        var existingPermissionClaims = existingClaims
            .Where(claim =>
                claim.Type == CustomClaimTypes.Permission)
            .ToArray();

        var requestedSet = requestedPermissions
            .ToHashSet(StringComparer.Ordinal);

        var existingSet = existingPermissionClaims
            .Select(claim => claim.Value)
            .ToHashSet(StringComparer.Ordinal);

        var claimsToRemove = existingPermissionClaims
            .Where(claim => !requestedSet.Contains(claim.Value))
            .ToArray();

        var permissionsToAdd = requestedPermissions
            .Where(permission => !existingSet.Contains(permission))
            .ToArray();

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        foreach (var claim in claimsToRemove)
        {
            var result =
                await _roleManager.RemoveClaimAsync(role, claim);

            if (!result.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);

                return BadRequest(new
                {
                    code = "PERMISSION_REMOVAL_FAILED",
                    message = "A permission could not be removed."
                });
            }
        }

        foreach (var permission in permissionsToAdd)
        {
            var result = await _roleManager.AddClaimAsync(
                role,
                new Claim(
                    CustomClaimTypes.Permission,
                    permission));

            if (!result.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);

                return BadRequest(new
                {
                    code = "PERMISSION_ASSIGNMENT_FAILED",
                    message = $"Permission '{permission}' could not be assigned."
                });
            }
        }

        await transaction.CommitAsync(cancellationToken);

        return Ok(new RolePermissionsResponse(
            role.Id,
            role.Name ?? string.Empty,
            requestedPermissions));
    }

    [HttpPost]
    [Authorize(Policy = Permissions.Roles.Manage)]
    public async Task<ActionResult<RoleListItemResponse>> Create(
        CreateRoleRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new
            {
                code = "INVALID_REQUEST",
                message = "Role name is required."
            });
        }

        var roleName = request.Name.Trim();

        if (await _roleManager.RoleExistsAsync(roleName))
        {
            return Conflict(new
            {
                code = "ROLE_ALREADY_EXISTS",
                message = "A role with this name already exists."
            });
        }

        var role = new IdentityRole<Guid>
        {
            Id = Guid.NewGuid(),
            Name = roleName
        };

        var result = await _roleManager.CreateAsync(role);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                code = "ROLE_CREATION_FAILED",
                message = "The role could not be created.",
                errors = result.Errors.Select(error => new
                {
                    code = error.Code,
                    description = error.Description
                })
            });
        }

        return Created(
            $"/api/v1/roles/{role.Id}",
            new RoleListItemResponse(
                role.Id,
                role.Name ?? string.Empty));
    }
}