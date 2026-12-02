using LensFlow.Api.Contracts.Roles;
using LensFlow.Application.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.Api.Controllers;

[ApiController]
[Route("api/v1/roles")]
public sealed class RolesController : ControllerBase
{
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;

    public RolesController(
        RoleManager<IdentityRole<Guid>> roleManager)
    {
        _roleManager = roleManager;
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