using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Velex.Models;

namespace Velex.Data;

public static class AdminUserSeeder
{
    public const string DefaultAdminEmail = "administrator@inovis.id";
    public const string DefaultAdminName = "Admin";
    public const string DefaultAdminPassword = "P@ssvv0rd";

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await SeedAsync(db);
    }

    public static async Task SeedAsync(AppDbContext db)
    {
        var now = DateTime.UtcNow;

        var admin = await db.Users.FirstOrDefaultAsync(u => u.Email == DefaultAdminEmail);
        if (admin == null)
        {
            admin = new User
            {
                Name = DefaultAdminName,
                Email = DefaultAdminEmail,
                Password = PasswordHasher.HashPassword(DefaultAdminPassword),
                Role = UserRoles.ADMIN,
                Status = true,
                CreatedAt = now,
                UpdatedAt = now,
                CreatedBy = 0,
                UpdatedBy = 0,
                DeletedAt = DateTime.MinValue
            };

            db.Users.Add(admin);
            await db.SaveChangesAsync();
            return;
        }

        var changed = false;
        if (admin.Role != UserRoles.ADMIN) { admin.Role = UserRoles.ADMIN; changed = true; }
        if (!admin.Status) { admin.Status = true; changed = true; }
        admin.Password = PasswordHasher.HashPassword(DefaultAdminPassword);
        changed = true;

        if (changed)
        {
            admin.UpdatedAt = now;
            admin.UpdatedBy = 0;
            await db.SaveChangesAsync();
        }
    }
}
