using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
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

        // veritabanı yoksa migration'larla oluştur
        await context.Database.MigrateAsync();

        // 1. Roller
        string[] roles = { AppRoles.Admin, AppRoles.Veteriner, AppRoles.Uye };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // 2. Admin hesabı
        await CreateUserAsync(userManager, "b241210013@sakarya.edu.tr", "Ömer Faruk Kaymas", AppRoles.Admin);

        // 3. Klinik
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

        var clinic = context.Clinics.First();

        // 4. Hizmetler (isimle kontrol ediliyor, eski veritabanında eksik olanlar eklenir)
        var defaultServices = new List<Service>
        {
            new() { Name = "Genel Muayene", Description = "Detaylı fiziksel muayene", DurationMinutes = 30, Price = 600 },
            new() { Name = "Karma Aşı", Description = "Yıllık koruyucu aşı uygulaması", DurationMinutes = 20, Price = 450 },
            new() { Name = "Diş Temizliği", Description = "Ultrasonik diş taşı temizliği", DurationMinutes = 45, Price = 1200 },
            new() { Name = "Kısırlaştırma", Description = "Kedi/köpek kısırlaştırma operasyonu", DurationMinutes = 90, Price = 3500 },
            new() { Name = "Tıraş ve Bakım", Description = "Yıkama, tüy kesimi, tırnak bakımı", DurationMinutes = 60, Price = 800 }
        };

        foreach (var s in defaultServices)
        {
            if (!context.Services.Any(x => x.Name == s.Name))
            {
                s.ClinicId = clinic.Id;
                context.Services.Add(s);
            }
        }
        await context.SaveChangesAsync();

        // 5. Hekimler
        var vetUser = await CreateUserAsync(userManager, "vet@sakarya.edu.tr", "Vet. Hek. Ahmet Yılmaz", AppRoles.Veteriner);
        var vetUser2 = await CreateUserAsync(userManager, "vet2@sakarya.edu.tr", "Vet. Hek. Zeynep Kara", AppRoles.Veteriner);

        var allServices = context.Services.ToList();

        var ahmet = await AddDoctorIfMissingAsync(context, "Vet. Hek. Ahmet Yılmaz", "Küçük Hayvan, Cerrahi",
            "10 yıllık klinik deneyimi var. Cerrahi operasyonlar ve genel muayene.",
            clinic.Id, vetUser.Id, allServices,
            new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday },
            new TimeSpan(9, 0, 0), new TimeSpan(17, 0, 0));

        await AddDoctorIfMissingAsync(context, "Vet. Hek. Zeynep Kara", "Egzotik Hayvan, Dermatoloji",
            "Kuş, tavşan ve sürüngen hastaları ile cilt hastalıkları üzerine çalışıyor.",
            clinic.Id, vetUser2.Id,
            allServices.Where(s => s.Name is "Genel Muayene" or "Karma Aşı" or "Tıraş ve Bakım").ToList(),
            new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday },
            new TimeSpan(10, 0, 0), new TimeSpan(16, 0, 0));

        // eski veritabanlarında hekimin hesabı bağlı değilse bağla
        if (ahmet != null && string.IsNullOrEmpty(ahmet.UserId))
        {
            ahmet.UserId = vetUser.Id;
            await context.SaveChangesAsync();
        }

        // 6. Demo üye, evcil hayvanlar, aşılar ve randevular (ekran görüntüleri / test için)
        var member = await CreateUserAsync(userManager, "uye@sakarya.edu.tr", "Ayşe Demir", AppRoles.Uye);

        if (!context.Pets.Any(p => p.OwnerId == member.Id))
        {
            var today = DateTime.Today;

            var pamuk = new Pet
            {
                Name = "Pamuk",
                Species = "Kedi",
                Breed = "Van Kedisi",
                BirthDate = today.AddYears(-3).AddMonths(-2),
                WeightKg = 4.2,
                OwnerId = member.Id
            };
            var karabas = new Pet
            {
                Name = "Karabaş",
                Species = "Köpek",
                Breed = "Golden Retriever",
                BirthDate = today.AddYears(-5),
                WeightKg = 31.5,
                OwnerId = member.Id
            };
            context.Pets.AddRange(pamuk, karabas);
            await context.SaveChangesAsync();

            context.Vaccinations.AddRange(
                new Vaccination { PetId = pamuk.Id, VaccineName = "Karma Aşı (FVRCP)", DateAdministered = today.AddMonths(-11), NextDueDate = today.AddDays(20) },
                new Vaccination { PetId = pamuk.Id, VaccineName = "Kuduz", DateAdministered = today.AddMonths(-6), NextDueDate = today.AddMonths(6) },
                new Vaccination { PetId = pamuk.Id, VaccineName = "İç-Dış Parazit", DateAdministered = today.AddMonths(-4), NextDueDate = today.AddMonths(-1), Notes = "Gecikti, hatırlatılacak." },
                new Vaccination { PetId = karabas.Id, VaccineName = "Karma Aşı (DHPPi+L)", DateAdministered = today.AddMonths(-2), NextDueDate = today.AddMonths(10) },
                new Vaccination { PetId = karabas.Id, VaccineName = "Kuduz", DateAdministered = today.AddMonths(-8), NextDueDate = today.AddMonths(4) }
            );

            var muayene = allServices.First(s => s.Name == "Genel Muayene");
            var asi = allServices.First(s => s.Name == "Karma Aşı");
            var dis = allServices.First(s => s.Name == "Diş Temizliği");
            var doctorId = ahmet?.Id ?? context.Doctors.First().Id;

            context.Appointments.AddRange(
                MakeAppointment(pamuk.Id, doctorId, muayene, PreviousWorkDay(today.AddDays(-10)).AddHours(10), AppointmentStatus.Completed,
                    "Genel durumu iyi. Kilo ideal aralıkta, tüyler sağlıklı. 6 ay sonra kontrol önerildi."),
                MakeAppointment(karabas.Id, doctorId, asi, PreviousWorkDay(today.AddDays(-5)).AddHours(11), AppointmentStatus.Completed,
                    "Karma aşı yapıldı, aşı sonrası reaksiyon gözlenmedi."),
                MakeAppointment(karabas.Id, doctorId, dis, PreviousWorkDay(today.AddDays(-3)).AddHours(14), AppointmentStatus.Completed,
                    "Diş taşları temizlendi. Sert mama ile beslenmesi önerildi."),
                MakeAppointment(pamuk.Id, doctorId, muayene, NextWorkDay(today.AddDays(2)).AddHours(11), AppointmentStatus.Pending, null)
            );

            await context.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser> CreateUserAsync(UserManager<ApplicationUser> userManager, string email, string fullName, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true
            };
            await userManager.CreateAsync(user, "sau");
        }

        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);

        return user;
    }

    private static async Task<Doctor?> AddDoctorIfMissingAsync(ApplicationDbContext context, string name, string specialty, string bio,
        int clinicId, string userId, List<Service> services, DayOfWeek[] days, TimeSpan start, TimeSpan end)
    {
        var existing = context.Doctors.FirstOrDefault(d => d.FullName == name);
        if (existing != null)
            return existing;

        var doctor = new Doctor
        {
            FullName = name,
            Specialty = specialty,
            Bio = bio,
            ClinicId = clinicId,
            UserId = userId,
            Services = services
        };
        context.Doctors.Add(doctor);
        await context.SaveChangesAsync();

        foreach (var day in days)
        {
            context.DoctorAvailabilities.Add(new DoctorAvailability
            {
                DoctorId = doctor.Id,
                DayOfWeek = day,
                StartTime = start,
                EndTime = end
            });
        }
        await context.SaveChangesAsync();
        return doctor;
    }

    private static Appointment MakeAppointment(int petId, int doctorId, Service service, DateTime start, AppointmentStatus status, string? notes)
    {
        return new Appointment
        {
            PetId = petId,
            DoctorId = doctorId,
            ServiceId = service.Id,
            StartDateTime = start,
            EndDateTime = start.AddMinutes(service.DurationMinutes),
            DurationMinutes = service.DurationMinutes,
            Fee = service.Price,
            Status = status,
            ExaminationNotes = notes
        };
    }

    // pazar günü hekim çalışmadığı için randevuları pazara denk getirmiyoruz
    private static DateTime NextWorkDay(DateTime date) => date.DayOfWeek == DayOfWeek.Sunday ? date.AddDays(1) : date;
    private static DateTime PreviousWorkDay(DateTime date) => date.DayOfWeek == DayOfWeek.Sunday ? date.AddDays(-1) : date;
}
