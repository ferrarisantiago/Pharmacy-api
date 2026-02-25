using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PharmacyApi.Auth;
using PharmacyApi.Controllers;
using PharmacyApi.Data;
using PharmacyApi.Dtos;
using PharmacyApi.Entities;
using Xunit;

namespace PharmacyApi.Tests;

public class AuthControllerTests
{
    [Fact]
    public async Task Login_ReturnsForbidden_WhenUserIsDeactivated()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddHttpContextAccessor();
        services.AddAuthentication();
        services.AddDbContext<PharmacyDbContext>(options => options.UseSqlite(connection));
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<PharmacyDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();
        services.Configure<JwtOptions>(options =>
        {
            options.Secret = "01234567890123456789012345678901";
            options.Issuer = "Tests";
            options.Audience = "Tests";
            options.ExpirationMinutes = 60;
        });

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<PharmacyDbContext>();
        await dbContext.Database.EnsureCreatedAsync();

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();

        var roleCreateResult = await roleManager.CreateAsync(new IdentityRole(IdentitySeedService.PharmacistRole));
        Assert.True(roleCreateResult.Succeeded);

        var user = new ApplicationUser
        {
            UserName = "inactive@local",
            Email = "inactive@local",
            EmailConfirmed = true,
            IsActive = false
        };

        var createUserResult = await userManager.CreateAsync(user, "Password123!");
        Assert.True(createUserResult.Succeeded);

        var addRoleResult = await userManager.AddToRoleAsync(user, IdentitySeedService.PharmacistRole);
        Assert.True(addRoleResult.Succeeded);

        var jwtTokenService = new JwtTokenService(scope.ServiceProvider.GetRequiredService<IOptions<JwtOptions>>());
        var controller = new AuthController(userManager, signInManager, jwtTokenService)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    RequestServices = scope.ServiceProvider
                }
            }
        };

        var result = await controller.Login(new AuthLoginRequestDto
        {
            Email = "inactive@local",
            Password = "Password123!"
        });

        var objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status403Forbidden, objectResult.StatusCode);

        var problem = Assert.IsType<ProblemDetails>(objectResult.Value);
        Assert.Equal("User is deactivated.", problem.Detail);
    }
}
