using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using UserManager.Data;
using UserManager.Models;

namespace UserManager.Services;

// OPTIONAL: only runs when development User Secrets contain admin email/password.
// Run EF Core migrations before launching the app with these secrets.
public static class AdminSeeder
{
    public static async Task SeedIfConfiguredAsync(WebApplication app)
    {
        if (!app.Environment.IsDevelopment()) return;

        var email = app.Configuration["SeedAdmin:Email"]?.Trim();
        var password = app.Configuration["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;

        using var scope = app.Services.CreateScope();
        var identityUsers = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<AppUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (!await roleManager.RoleExistsAsync("Admin"))
        {
            var added = await roleManager.CreateAsync(new IdentityRole<Guid>("Admin"));
            if (!added.Succeeded)
                throw new InvalidOperationException("Cannot seed Admin role: " + string.Join(", ", added.Errors.Select(e => e.Description)));
        }

        var user = await identityUsers.FindByEmailAsync(email);
        if (user == null)
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            user = new AppUser { Id = Guid.NewGuid(), Email = email, UserName = email, FullName = "Demo Administrator" };
            var result = await identityUsers.CreateAsync(user, password);
            if (!result.Succeeded)
                throw new InvalidOperationException("Cannot seed admin: " + string.Join(", ", result.Errors.Select(e => e.Description)));

            db.UserProfiles.Add(new User
            {
                Id = user.Id,
                Email = email,
                FirstName = "Demo",
                LastName = "Administrator",
                Role = "Admin",
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            var granted = await identityUsers.AddToRoleAsync(user, "Admin");
            if (!granted.Succeeded)
                throw new InvalidOperationException("Cannot assign Admin role.");
            await tx.CommitAsync();
        }
        // No automatic promotion of existing users to Admin.
    }
}
