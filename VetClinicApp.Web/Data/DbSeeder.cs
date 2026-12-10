using Microsoft.AspNetCore.Identity;
using VetClinicApp.Web.Models.Entities;

namespace VetClinicApp.Web.Data;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";
}

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

        // 1. Rolleri oluştur
        string[] roles = { AppRoles.Admin, AppRoles.Veteriner, AppRoles.Uye };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. Admin hesabını oluştur
        const string adminEmail = "b241210013@sakarya.edu.tr";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "Ömer Faruk Kaymas",
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(adminUser, "sau");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, AppRoles.Admin);
            }
        }

        // 3. Başlangıç için varsayılan bir klinik ekle
        if (!context.Clinics.Any())
        {
            context.Clinics.Add(new Clinic
            {
                Name = "Sakarya Merkez Veteriner Kliniği",
                Address = "Serdivan, Sakarya",
                PhoneNumber = "0264 000 00 00",
                OpeningTime = new TimeSpan(9, 0, 0),
                ClosingTime = new TimeSpan(18, 0, 0)
            });
            await context.SaveChangesAsync();
        }
    }
}