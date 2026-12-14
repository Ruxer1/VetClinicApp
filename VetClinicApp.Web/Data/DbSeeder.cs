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

        var defaultClinic = context.Clinics.First();

        // 4. Başlangıç hizmetleri
        if (!context.Services.Any())
        {
            context.Services.AddRange(
                new Service { Name = "Genel Muayene", Description = "Detaylı fiziksel muayene", DurationMinutes = 30, Price = 600, ClinicId = defaultClinic.Id },
                new Service { Name = "Karma Aşı", Description = "Yıllık koruyucu aşı uygulaması", DurationMinutes = 20, Price = 450, ClinicId = defaultClinic.Id },
                new Service { Name = "Diş Temizliği", Description = "Ultrasonik diş taşı temizliği", DurationMinutes = 45, Price = 1200, ClinicId = defaultClinic.Id }
            );
            await context.SaveChangesAsync();
        }

        // 5. Başlangıç veteriner hekimi ve müsaitlik saatleri
        if (!context.Doctors.Any())
        {
            var allServices = context.Services.ToList();
            var sampleDoctor = new Doctor
            {
                FullName = "Vet. Hek. Ahmet Yılmaz",
                Specialty = "Küçük Hayvan & İç Hastalıkları",
                Bio = "10 yıllık klinik deneyimi.",
                ClinicId = defaultClinic.Id,
                Services = allServices
            };

            context.Doctors.Add(sampleDoctor);
            await context.SaveChangesAsync();

            var workDays = new[]
            {
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday
            };

            foreach (var day in workDays)
            {
                context.DoctorAvailabilities.Add(new DoctorAvailability
                {
                    DoctorId = sampleDoctor.Id,
                    DayOfWeek = day,
                    StartTime = new TimeSpan(9, 0, 0),
                    EndTime = new TimeSpan(17, 0, 0)
                });
            }

            await context.SaveChangesAsync();
        }
        
        // 6. Test için Veteriner rolünde kullanıcı oluştur ve ilk hekime bağla
        const string vetEmail = "vet@sakarya.edu.tr";
        var vetUser = await userManager.FindByEmailAsync(vetEmail);
        if (vetUser == null)
        {
            vetUser = new ApplicationUser
            {
                UserName = vetEmail,
                Email = vetEmail,
                FullName = "Vet. Hek. Ahmet Yılmaz",
                EmailConfirmed = true
            };

            var vetResult = await userManager.CreateAsync(vetUser, "sau");
            if (vetResult.Succeeded)
            {
                await userManager.AddToRoleAsync(vetUser, AppRoles.Veteriner);
            }
        }

        var firstDoctor = context.Doctors.FirstOrDefault();
        if (firstDoctor != null && string.IsNullOrEmpty(firstDoctor.UserId) && vetUser != null)
        {
            firstDoctor.UserId = vetUser.Id;
            await context.SaveChangesAsync();
        }
    }
}