using Microsoft.AspNetCore.Identity;
using PharmacyApi.Entities;

namespace PharmacyApi.Auth;

public static class IdentitySeedService
{
    public const string PharmacistRole = "Pharmacist";
    public const string StorageRole = "Storage";
    public const string SupervisorRole = "Supervisor";

    public static async Task SeedDevelopmentUsersAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeed");

        await EnsureRoleAsync(roleManager, PharmacistRole, logger);
        await EnsureRoleAsync(roleManager, StorageRole, logger);
        await EnsureRoleAsync(roleManager, SupervisorRole, logger);

        await EnsureUserAsync(userManager, "pharmacist@local", "Password123!", PharmacistRole, logger);
        await EnsureUserAsync(userManager, "storage@local", "Password123!", StorageRole, logger);
        await EnsureUserAsync(userManager, "supervisor@local", "Password123!", SupervisorRole, logger);
    }

    private static async Task EnsureRoleAsync(RoleManager<IdentityRole> roleManager, string roleName, ILogger logger)
    {
        if (await roleManager.RoleExistsAsync(roleName))
        {
            return;
        }

        var result = await roleManager.CreateAsync(new IdentityRole(roleName));
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"Failed to seed role '{roleName}': {string.Join(", ", result.Errors.Select(e => e.Description))}");
        }

        logger.LogInformation("Seeded role {RoleName}", roleName);
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string role,
        ILogger logger)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                IsActive = true
            };

            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException($"Failed to seed user '{email}': {string.Join(", ", createResult.Errors.Select(e => e.Description))}");
            }

            logger.LogInformation("Seeded user {Email}", email);
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var addRoleResult = await userManager.AddToRoleAsync(user, role);
            if (!addRoleResult.Succeeded)
            {
                throw new InvalidOperationException($"Failed to assign role '{role}' to '{email}': {string.Join(", ", addRoleResult.Errors.Select(e => e.Description))}");
            }
        }
    }
}
