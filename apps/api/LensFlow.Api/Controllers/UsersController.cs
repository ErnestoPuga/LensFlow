using LensFlow.Api.Contracts.Users;
using LensFlow.Application.Common.Authorization;
using LensFlow.Infrastructure.Identity;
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

    public UsersController(
        UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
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