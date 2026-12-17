using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Souqly.DataAccess.Entities.Identity;
using Souqly.Domain.Constants;

namespace Souqly.DataAccess.Services.Identity;

public static class IdentitySeeder
{
    // Creates the five roles and, if configured (User Secrets), the first administrator.
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        try
        {
            using var scope = services.CreateScope();
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            foreach (var role in AppRoles.All)
                if (!await roles.RoleExistsAsync(role))
                    await roles.CreateAsync(new IdentityRole<Guid>(role));

            var email = configuration["Seed:AdminEmail"];
            var password = configuration["Seed:AdminPassword"];
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;
            if (await users.FindByEmailAsync(email) is not null) return; // never promote an existing account

            var admin = new ApplicationUser
            {
                Id = Guid.NewGuid(), UserName = email, Email = email, FullName = "Administrator", EmailConfirmed = true
            };
            var result = await users.CreateAsync(admin, password);
            if (result.Succeeded) await users.AddToRoleAsync(admin, AppRoles.Administrator);
            else logger.LogWarning("Admin seed failed: {Errors}", string.Join("; ", result.Errors.Select(e => e.Description)));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Identity seeding failed. Did you run 'dotnet ef database update'?");
        }
    }
}
