using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyApi.Auth;
using PharmacyApi.Dtos;
using PharmacyApi.Entities;

namespace PharmacyApi.Controllers;

[ApiController]
[Route("api/admin/users")]
[Authorize(Roles = IdentitySeedService.SupervisorRole)]
public class AdminUsersController(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager) : ControllerBase
{
    private static readonly string[] SupportedRoles =
    [
        IdentitySeedService.PharmacistRole,
        IdentitySeedService.StorageRole,
        IdentitySeedService.SupervisorRole
    ];

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<AdminUserDto>>> GetUsers()
    {
        var users = await userManager.Users
            .AsNoTracking()
            .OrderBy(u => u.Email)
            .ToListAsync();

        var result = new List<AdminUserDto>(users.Count);
        foreach (var user in users)
        {
            result.Add(await MapUserAsync(user));
        }

        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<AdminUserDto>> CreateUser([FromBody] AdminCreateUserRequestDto request)
    {
        var normalizedEmail = request.Email.Trim();
        var resolvedRole = await ResolveSupportedRoleAsync(request.Role);
        if (resolvedRole is null)
        {
            return BadRequestProblem("Role must be one of Pharmacist, Storage, or Supervisor.");
        }

        var user = new ApplicationUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            EmailConfirmed = true,
            IsActive = true
        };

        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            return IdentityErrorsProblem(StatusCodes.Status400BadRequest, "Failed to create user.", createResult.Errors);
        }

        var roleResult = await userManager.AddToRoleAsync(user, resolvedRole);
        if (!roleResult.Succeeded)
        {
            return IdentityErrorsProblem(StatusCodes.Status400BadRequest, "Failed to assign role.", roleResult.Errors);
        }

        var dto = await MapUserAsync(user);
        return Created($"/api/admin/users/{user.Id}", dto);
    }

    [HttpPut("{id}/role")]
    public async Task<ActionResult<AdminUserDto>> ChangeRole(string id, [FromBody] AdminUpdateUserRoleRequestDto request)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var resolvedRole = await ResolveSupportedRoleAsync(request.Role);
        if (resolvedRole is null)
        {
            return BadRequestProblem("Role must be one of Pharmacist, Storage, or Supervisor.");
        }

        var currentRoles = await userManager.GetRolesAsync(user);
        if (currentRoles.Count > 0)
        {
            var removeResult = await userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!removeResult.Succeeded)
            {
                return IdentityErrorsProblem(StatusCodes.Status400BadRequest, "Failed to update user role.", removeResult.Errors);
            }
        }

        var addResult = await userManager.AddToRoleAsync(user, resolvedRole);
        if (!addResult.Succeeded)
        {
            return IdentityErrorsProblem(StatusCodes.Status400BadRequest, "Failed to update user role.", addResult.Errors);
        }

        return Ok(await MapUserAsync(user));
    }

    [HttpPost("{id}/deactivate")]
    public async Task<ActionResult<AdminUserDto>> DeactivateUser(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        if (user.IsActive)
        {
            user.IsActive = false;
            var result = await userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                return IdentityErrorsProblem(StatusCodes.Status400BadRequest, "Failed to deactivate user.", result.Errors);
            }
        }

        return Ok(await MapUserAsync(user));
    }

    [HttpPost("{id}/activate")]
    public async Task<ActionResult<AdminUserDto>> ActivateUser(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        if (!user.IsActive)
        {
            user.IsActive = true;
            var result = await userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                return IdentityErrorsProblem(StatusCodes.Status400BadRequest, "Failed to activate user.", result.Errors);
            }
        }

        return Ok(await MapUserAsync(user));
    }

    private async Task<AdminUserDto> MapUserAsync(ApplicationUser user)
    {
        var roles = (await userManager.GetRolesAsync(user))
            .OrderBy(r => r)
            .ToArray();

        return new AdminUserDto(
            user.Id,
            user.Email ?? string.Empty,
            user.IsActive,
            roles);
    }

    private async Task<string?> ResolveSupportedRoleAsync(string role)
    {
        var trimmedRole = role.Trim();
        var resolvedRole = SupportedRoles.FirstOrDefault(r => string.Equals(r, trimmedRole, StringComparison.OrdinalIgnoreCase));
        if (resolvedRole is null)
        {
            return null;
        }

        return await roleManager.RoleExistsAsync(resolvedRole) ? resolvedRole : null;
    }

    private ActionResult BadRequestProblem(string detail)
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Invalid user request",
            Detail = detail
        };

        return new ObjectResult(problem) { StatusCode = StatusCodes.Status400BadRequest };
    }

    private ActionResult IdentityErrorsProblem(int statusCode, string detail, IEnumerable<IdentityError> errors)
    {
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = "Identity operation failed",
            Detail = detail
        };
        problem.Extensions["errors"] = errors.Select(e => e.Description).ToArray();

        return new ObjectResult(problem) { StatusCode = statusCode };
    }
}
