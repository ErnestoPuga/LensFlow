using LensFlow.Api.Contracts.Users;
using LensFlow.Application.Common.Authorization;
using LensFlow.Infrastructure.Identity;
using LensFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LensFlow.Api.Controllers;

[ApiController]
[Route("api/v1/users")]
public sealed class UsersController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly LensFlowDbContext _dbContext;

    public UsersController(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        LensFlowDbContext dbContext)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _dbContext = dbContext;
    }

    [HttpGet]
    [Authorize(Policy = Permissions.Users.View)]
    public async Task<ActionResult<IEnumerable<UserListItemResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var users = await _userManager.Users
            .AsNoTracking()
            .OrderBy(user => user.FirstName)
            .ThenBy(user => user.LastName)
            .Select(user => new UserListItemResponse(
                user.Id,
                user.Email ?? string.Empty,
                user.FirstName,
                user.LastName,
                user.IsActive))
            .ToListAsync(cancellationToken);

        return Ok(users);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.Users.View)]
    public async Task<ActionResult<UserDetailsResponse>> GetById(Guid id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());

        if (user is null)
        {
            return NotFound(new
            {
                code = "USER_NOT_FOUND",
                message = "The requested user was not found."
            });
        }

        var roles = await _userManager.GetRolesAsync(user);

        return Ok(new UserDetailsResponse(
            user.Id,
            user.Email ?? string.Empty,
            user.FirstName,
            user.LastName,
            user.IsActive,
            user.EmailConfirmed,
            user.CreatedAtUtc,
            roles.ToArray()));
    }

    [HttpGet("{id:guid}/roles")]
    [Authorize(Policy = Permissions.Users.View)]
    [Authorize(Policy = Permissions.Roles.View)]
    public async Task<ActionResult<UserRolesResponse>> GetRoles(
        Guid id,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());

        if (user is null)
        {
            return NotFound(new
            {
                code = "USER_NOT_FOUND",
                message = "The requested user was not found."
            });
        }

        var roleNames = await _userManager.GetRolesAsync(user);

        var roles = await _roleManager.Roles
            .AsNoTracking()
            .Where(role =>
                role.Name != null &&
                roleNames.Contains(role.Name))
            .OrderBy(role => role.Name)
            .Select(role => new UserRoleItemResponse(
                role.Id,
                role.Name ?? string.Empty))
            .ToListAsync(cancellationToken);

        return Ok(new UserRolesResponse(
            user.Id,
            user.Email ?? string.Empty,
            roles));
    }

    [HttpPut("{id:guid}/roles")]
    [Authorize(Policy = Permissions.Users.Manage)]
    [Authorize(Policy = Permissions.Roles.Manage)]
    public async Task<ActionResult<UserRolesResponse>> UpdateRoles(
        Guid id,
        UpdateUserRolesRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());

        if (user is null)
        {
            return NotFound(new
            {
                code = "USER_NOT_FOUND",
                message = "The requested user was not found."
            });
        }

        var requestedRoleIds = (request.RoleIds ??
            Array.Empty<Guid>())
            .Distinct()
            .ToArray();

        var requestedRoles = await _roleManager.Roles
            .Where(role => requestedRoleIds.Contains(role.Id))
            .ToListAsync(cancellationToken);

        if (requestedRoles.Count != requestedRoleIds.Length)
        {
            var existingIds = requestedRoles
                .Select(role => role.Id)
                .ToHashSet();

            var invalidRoleIds = requestedRoleIds
                .Where(roleId => !existingIds.Contains(roleId))
                .ToArray();

            return BadRequest(new
            {
                code = "INVALID_ROLES",
                message = "One or more roles do not exist.",
                roleIds = invalidRoleIds
            });
        }

        var currentRoleNames =
            await _userManager.GetRolesAsync(user);

        var requestedRoleNames = requestedRoles
            .Where(role => !string.IsNullOrWhiteSpace(role.Name))
            .Select(role => role.Name!)
            .ToArray();

        var rolesToRemove = currentRoleNames
            .Except(
                requestedRoleNames,
                StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var rolesToAdd = requestedRoleNames
            .Except(
                currentRoleNames,
                StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (rolesToRemove.Contains(
            "Administrator",
            StringComparer.OrdinalIgnoreCase))
        {
            var administrators =
                await _userManager.GetUsersInRoleAsync("Administrator");

            if (administrators.Count <= 1)
            {
                return Conflict(new
                {
                    code = "LAST_ADMINISTRATOR",
                    message =
                        "The last Administrator role cannot be removed."
                });
            }
        }

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        if (rolesToRemove.Length > 0)
        {
            var removeResult =
                await _userManager.RemoveFromRolesAsync(
                    user,
                    rolesToRemove);

            if (!removeResult.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);

                return BadRequest(new
                {
                    code = "ROLE_REMOVAL_FAILED",
                    message =
                        "One or more roles could not be removed.",
                    errors = removeResult.Errors.Select(error => new
                    {
                        code = error.Code,
                        description = error.Description
                    })
                });
            }
        }

        if (rolesToAdd.Length > 0)
        {
            var addResult =
                await _userManager.AddToRolesAsync(
                    user,
                    rolesToAdd);

            if (!addResult.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);

                return BadRequest(new
                {
                    code = "ROLE_ASSIGNMENT_FAILED",
                    message =
                        "One or more roles could not be assigned.",
                    errors = addResult.Errors.Select(error => new
                    {
                        code = error.Code,
                        description = error.Description
                    })
                });
            }
        }

        var securityStampResult =
            await _userManager.UpdateSecurityStampAsync(user);

        if (!securityStampResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);

            return BadRequest(new
            {
                code = "SECURITY_STAMP_UPDATE_FAILED",
                message =
                    "The user security stamp could not be updated."
            });
        }

        await transaction.CommitAsync(cancellationToken);

        var finalRoleNames =
            await _userManager.GetRolesAsync(user);

        var finalRoles = await _roleManager.Roles
            .AsNoTracking()
            .Where(role =>
                role.Name != null &&
                finalRoleNames.Contains(role.Name))
            .OrderBy(role => role.Name)
            .Select(role => new UserRoleItemResponse(
                role.Id,
                role.Name ?? string.Empty))
            .ToListAsync(cancellationToken);

        return Ok(new UserRolesResponse(
            user.Id,
            user.Email ?? string.Empty,
            finalRoles));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.Users.Manage)]
    public async Task<ActionResult<UserDetailsResponse>> Update(
        Guid id,
        UpdateUserRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.FirstName) ||
            string.IsNullOrWhiteSpace(request.LastName))
        {
            return BadRequest(new
            {
                code = "INVALID_REQUEST",
                message = "Email, first name and last name are required."
            });
        }

        var user = await _userManager.FindByIdAsync(id.ToString());

        if (user is null)
        {
            return NotFound(new
            {
                code = "USER_NOT_FOUND",
                message = "The requested user was not found."
            });
        }

        var email = request.Email.Trim();

        var userWithSameEmail =
            await _userManager.FindByEmailAsync(email);

        if (userWithSameEmail is not null &&
            userWithSameEmail.Id != user.Id)
        {
            return Conflict(new
            {
                code = "EMAIL_ALREADY_EXISTS",
                message = "A user with this email already exists."
            });
        }

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();

        var setEmailResult =
            await _userManager.SetEmailAsync(user, email);

        if (!setEmailResult.Succeeded)
        {
            return BadRequest(new
            {
                code = "EMAIL_UPDATE_FAILED",
                message = "The email could not be updated.",
                errors = setEmailResult.Errors.Select(error => new
                {
                    code = error.Code,
                    description = error.Description
                })
            });
        }

        var setUserNameResult =
            await _userManager.SetUserNameAsync(user, email);

        if (!setUserNameResult.Succeeded)
        {
            return BadRequest(new
            {
                code = "USERNAME_UPDATE_FAILED",
                message = "The username could not be updated.",
                errors = setUserNameResult.Errors.Select(error => new
                {
                    code = error.Code,
                    description = error.Description
                })
            });
        }

        var updateResult =
            await _userManager.UpdateAsync(user);

        if (!updateResult.Succeeded)
        {
            return BadRequest(new
            {
                code = "USER_UPDATE_FAILED",
                message = "The user could not be updated.",
                errors = updateResult.Errors.Select(error => new
                {
                    code = error.Code,
                    description = error.Description
                })
            });
        }

        var roles =
            await _userManager.GetRolesAsync(user);

        return Ok(new UserDetailsResponse(
            user.Id,
            user.Email ?? string.Empty,
            user.FirstName,
            user.LastName,
            user.IsActive,
            user.EmailConfirmed,
            user.CreatedAtUtc,
            roles.ToArray()));
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = Permissions.Users.Manage)]
    public async Task<ActionResult<UserDetailsResponse>> UpdateStatus(
        Guid id,
        UpdateUserStatusRequest request)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());

        if (user is null)
        {
            return NotFound(new
            {
                code = "USER_NOT_FOUND",
                message = "The requested user was not found."
            });
        }

        user.IsActive = request.IsActive;

        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                code = "USER_STATUS_UPDATE_FAILED",
                message = "The user status could not be updated.",
                errors = result.Errors.Select(error => new
                {
                    code = error.Code,
                    description = error.Description
                })
            });
        }

        var roles = await _userManager.GetRolesAsync(user);

        return Ok(new UserDetailsResponse(
            user.Id,
            user.Email ?? string.Empty,
            user.FirstName,
            user.LastName,
            user.IsActive,
            user.EmailConfirmed,
            user.CreatedAtUtc,
            roles.ToArray()));
    }

    [HttpPost]
    [Authorize(Policy = Permissions.Users.Manage)]
    public async Task<ActionResult<UserListItemResponse>> Create(
        CreateUserRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.FirstName) ||
            string.IsNullOrWhiteSpace(request.LastName) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new
            {
                code = "INVALID_REQUEST",
                message = "Email, first name, last name and password are required."
            });
        }

        var email = request.Email.Trim();

        var existingUser =
            await _userManager.FindByEmailAsync(email);

        if (existingUser is not null)
        {
            return Conflict(new
            {
                code = "EMAIL_ALREADY_EXISTS",
                message = "A user with this email already exists."
            });
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            IsActive = true,
            LockoutEnabled = true,
            EmailConfirmed = false,
            CreatedAtUtc = DateTime.UtcNow
        };

        var result =
            await _userManager.CreateAsync(
                user,
                request.Password);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                code = "USER_CREATION_FAILED",
                message = "The user could not be created.",
                errors = result.Errors.Select(error => new
                {
                    code = error.Code,
                    description = error.Description
                })
            });
        }

        var response = new UserListItemResponse(
            user.Id,
            user.Email ?? string.Empty,
            user.FirstName,
            user.LastName,
            user.IsActive);

        return Created(
            $"/api/v1/users/{user.Id}",
            response);
    }
}