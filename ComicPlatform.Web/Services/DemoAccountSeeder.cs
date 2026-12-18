using ComicPlatform.Data.Entities;
using Microsoft.AspNetCore.Identity;

namespace ComicPlatform.Web.Services;

public static class DemoAccountSeeder
{
    private static readonly string[] Roles = ["Reader", "Author", "Administrator"];

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        await using var scope = services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        foreach (var role in Roles)
        {
            var email = configuration[$"DemoAccounts:{role}:Email"];
            var password = configuration[$"DemoAccounts:{role}:Password"];
            if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password))
                continue;
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                throw new InvalidOperationException(
                    $"Both email and password must be configured for the {role} demo account.");

            var user = await users.FindByEmailAsync(email);
            if (user == null)
            {
                user = new AppUser
                {
                    UserName = email,
                    Email = email,
                    DisplayName = $"Demo {role}"
                };
                var createResult = await users.CreateAsync(user, password);
                if (!createResult.Succeeded)
                    throw new InvalidOperationException(
                        $"Could not create the configured {role} demo account: " +
                        string.Join("; ", createResult.Errors.Select(error => error.Description)));
            }

            if (!await users.IsInRoleAsync(user, role))
            {
                var roleResult = await users.AddToRoleAsync(user, role);
                if (!roleResult.Succeeded)
                    throw new InvalidOperationException(
                        $"Could not assign the {role} role to its demo account: " +
                        string.Join("; ", roleResult.Errors.Select(error => error.Description)));
            }
        }
    }
}
