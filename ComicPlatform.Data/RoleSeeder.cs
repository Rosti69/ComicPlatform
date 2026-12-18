using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using ComicPlatform.Data.Entities;

namespace ComicPlatform.Data;

public static class RoleSeeder
{
    public static async Task SeedRolesAsync(
        IServiceProvider serviceProvider,
        string? administratorEmail = null)
    {
        using var scope = serviceProvider.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        string[] roles = ["Reader", "Author", "Administrator"];

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));

                if (!result.Succeeded)
                {
                    var errors = string.Join("; ", result.Errors.Select(error => error.Description));
                    throw new InvalidOperationException($"Failed to create role {role}: {errors}");
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(administratorEmail))
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var administrator = await userManager.FindByEmailAsync(administratorEmail.Trim());
            if (administrator is not null &&
                !await userManager.IsInRoleAsync(administrator, "Administrator"))
            {
                var result = await userManager.AddToRoleAsync(administrator, "Administrator");
                if (!result.Succeeded)
                {
                    var errors = string.Join("; ", result.Errors.Select(error => error.Description));
                    throw new InvalidOperationException(
                        $"Failed to assign the Administrator role to {administratorEmail}: {errors}");
                }
            }
        }
    }
}
