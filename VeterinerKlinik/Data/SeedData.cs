using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data;

/// <summary>
/// Uygulama her açıldığında çalışır: bekleyen migration'ları uygular,
/// rolleri ve ödevde istenen admin hesabını (yoksa) oluşturur.
/// </summary>
public static class SeedData
{
    public const string AdminEmail = "b231210303@sakarya.edu.tr";
    public const string AdminSifre = "sau";

    public static async Task CalistirAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await db.Database.MigrateAsync();

        foreach (var rol in Roller.Tumu)
        {
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));
        }

        var admin = await userManager.FindByEmailAsync(AdminEmail);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = AdminEmail,
                Email = AdminEmail,
                EmailConfirmed = true,
                Ad = "Sistem",
                Soyad = "Yöneticisi"
            };
            var sonuc = await userManager.CreateAsync(admin, AdminSifre);
            if (!sonuc.Succeeded)
                throw new InvalidOperationException("Admin oluşturulamadı: " +
                    string.Join(", ", sonuc.Errors.Select(e => e.Description)));
        }

        if (!await userManager.IsInRoleAsync(admin, Roller.Admin))
            await userManager.AddToRoleAsync(admin, Roller.Admin);
    }
}
