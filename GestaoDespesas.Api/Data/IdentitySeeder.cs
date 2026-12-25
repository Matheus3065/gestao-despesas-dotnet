using Microsoft.AspNetCore.Identity;

namespace GestaoDespesas.Api.Data;

// Creates the initial data Identity needs: the Admin role and one admin user.
// "Seeding" means inserting data that must exist for the app to be usable.
public static class IdentitySeeder
{
    public const string AdminRole = "Admin";

    public static async Task SeedAdminAsync(IServiceProvider services, IConfiguration configuration)
    {
        // Scoped services (UserManager, RoleManager) need a scope when
        // resolved outside of an HTTP request
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

        if (!await roleManager.RoleExistsAsync(AdminRole))
        {
            await roleManager.CreateAsync(new IdentityRole(AdminRole));
        }

        var email = configuration["Admin:Email"];
        var password = configuration["Admin:Password"];

        // Without configured credentials, no admin user is created
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var admin = await userManager.FindByEmailAsync(email);

        if (admin is null)
        {
            admin = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
            var result = await userManager.CreateAsync(admin, password);

            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Could not create the admin user: {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(admin, AdminRole))
        {
            await userManager.AddToRoleAsync(admin, AdminRole);
        }
    }
}