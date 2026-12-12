using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SalesBillingSystem.Models;

namespace SalesBillingSystem.Data;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in new[] { Roles.Administrator, Roles.SalesClerk })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));
                EnsureSucceeded(result, $"creating the {role} role");
            }
        }

        var email = configuration["BootstrapAdmin:Email"];
        var password = configuration["BootstrapAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Configure BootstrapAdmin:Email and BootstrapAdmin:Password in User Secrets or the application environment.");
        }

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                DisplayName = configuration["BootstrapAdmin:DisplayName"] ?? "Administrator",
                EmailConfirmed = true
            };
            EnsureSucceeded(await userManager.CreateAsync(admin, password), "creating the initial administrator");
        }

        if (!await userManager.IsInRoleAsync(admin, Roles.Administrator))
        {
            EnsureSucceeded(
                await userManager.AddToRoleAsync(admin, Roles.Administrator),
                "assigning the Administrator role");
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Identity failed while {operation}: {errors}");
        }
    }
}
