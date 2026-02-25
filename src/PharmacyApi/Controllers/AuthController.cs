using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PharmacyApi.Auth;
using PharmacyApi.Dtos;
using PharmacyApi.Entities;

namespace PharmacyApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    JwtTokenService jwtTokenService) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthLoginResponseDto>> Login([FromBody] AuthLoginRequestDto request)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            return UnauthorizedProblem("Invalid email or password.");
        }

        if (!user.IsActive)
        {
            return ForbiddenProblem("User is deactivated.");
        }

        var passwordResult = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: false);
        if (!passwordResult.Succeeded)
        {
            return UnauthorizedProblem("Invalid email or password.");
        }

        var roles = await userManager.GetRolesAsync(user);
        var primaryRole = roles.FirstOrDefault() ?? string.Empty;
        var token = jwtTokenService.CreateToken(user, roles);

        return Ok(new AuthLoginResponseDto(token, primaryRole, user.Email ?? string.Empty));
    }

    [HttpGet("me")]
    [Authorize]
    public ActionResult<AuthMeResponseDto> Me()
    {
        var email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        return Ok(new AuthMeResponseDto(email, role));
    }

    private ActionResult UnauthorizedProblem(string detail)
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "Authentication failed",
            Detail = detail
        };

        return new ObjectResult(problem) { StatusCode = StatusCodes.Status401Unauthorized };
    }

    private ActionResult ForbiddenProblem(string detail)
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status403Forbidden,
            Title = "Access denied",
            Detail = detail
        };

        return new ObjectResult(problem) { StatusCode = StatusCodes.Status403Forbidden };
    }
}
