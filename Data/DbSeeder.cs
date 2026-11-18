using Microsoft.EntityFrameworkCore;
using UserManagement.Models;

namespace UserManagement.Data;

public static class DbSeeder
{
    public static async Task SeedAdminAsync(IServiceProvider sp)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var cfg = scope.ServiceProvider.GetRequiredService<IConfiguration>().GetSection("SeedAdmin");

        var username = cfg["Username"];
        var password = cfg["Password"];
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password)) return;
        if (await db.Users.AnyAsync(u => u.Username == username)) return;

        var admin = new User
        {
            Username = username,
            Email = cfg["Email"] ?? "admin@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password)
        };
        admin.UserRoles.Add(new UserRole { RoleId = 1 }); // Admin
        db.Users.Add(admin);
        await db.SaveChangesAsync();
    }
}
