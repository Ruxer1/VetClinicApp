using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinicApp.Web.Data;
using VetClinicApp.Web.Models.Entities;
using VetClinicApp.Web.Models.ViewModels;

namespace VetClinicApp.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class DoctorsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public DoctorsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var doctors = await _context.Doctors
            .Include(d => d.Clinic)
            .Include(d => d.User)
            .Include(d => d.Services)
            .Include(d => d.Availabilities)
            .OrderBy(d => d.FullName)
            .ToListAsync();

        return View(doctors);
    }

    public async Task<IActionResult> Create()
    {
        var model = new DoctorFormViewModel();
        await PopulateFormListsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DoctorFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateFormListsAsync(model);
            return View(model);
        }

        var selectedServices = await _context.Services
            .Where(s => model.SelectedServiceIds.Contains(s.Id))
            .ToListAsync();

        string? linkedUserId = await EnsureVetUserAsync(model.VetAccountEmail, model.FullName);

        var doctor = new Doctor
        {
            FullName = model.FullName,
            Specialty = model.Specialty,
            Bio = model.Bio,
            ClinicId = model.ClinicId,
            UserId = linkedUserId,
            Services = selectedServices
        };

        _context.Doctors.Add(doctor);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"{doctor.FullName} eklendi. Şimdi müsaitlik saatlerini tanımlayabilirsiniz.";
        return RedirectToAction(nameof(Availabilities), new { id = doctor.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var doctor = await _context.Doctors
            .Include(d => d.Services)
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (doctor == null) return NotFound();

        var model = new DoctorFormViewModel
        {
            Id = doctor.Id,
            FullName = doctor.FullName,
            Specialty = doctor.Specialty,
            Bio = doctor.Bio,
            ClinicId = doctor.ClinicId,
            VetAccountEmail = doctor.User?.Email,
            SelectedServiceIds = doctor.Services.Select(s => s.Id).ToList()
        };

        await PopulateFormListsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DoctorFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            await PopulateFormListsAsync(model);
            return View(model);
        }

        var doctor = await _context.Doctors
            .Include(d => d.Services)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (doctor == null) return NotFound();

        doctor.FullName = model.FullName;
        doctor.Specialty = model.Specialty;
        doctor.Bio = model.Bio;
        doctor.ClinicId = model.ClinicId;

        if (!string.IsNullOrWhiteSpace(model.VetAccountEmail))
            doctor.UserId = await EnsureVetUserAsync(model.VetAccountEmail, model.FullName);

        doctor.Services.Clear();
        var selectedServices = await _context.Services
            .Where(s => model.SelectedServiceIds.Contains(s.Id))
            .ToListAsync();
        foreach (var s in selectedServices)
            doctor.Services.Add(s);

        await _context.SaveChangesAsync();
        TempData["Success"] = $"{doctor.FullName} bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var doctor = await _context.Doctors.Include(d => d.Clinic).FirstOrDefaultAsync(d => d.Id == id);
        if (doctor == null) return NotFound();
        return View(doctor);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var doctor = await _context.Doctors
            .Include(d => d.Appointments)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (doctor == null) return NotFound();

        if (doctor.Appointments.Any())
        {
            TempData["Error"] = "Bu hekime ait randevu kayıtları bulunduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _context.Doctors.Remove(doctor);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"{doctor.FullName} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Doctors/Availabilities/5
    public async Task<IActionResult> Availabilities(int id)
    {
        var doctor = await _context.Doctors
            .Include(d => d.Availabilities)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (doctor == null) return NotFound();
        return View(doctor);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability(int doctorId, DayOfWeek dayOfWeek, TimeSpan startTime, TimeSpan endTime)
    {
        if (endTime <= startTime)
        {
            TempData["Error"] = "Bitiş saati başlangıç saatinden büyük olmalıdır.";
            return RedirectToAction(nameof(Availabilities), new { id = doctorId });
        }

        _context.DoctorAvailabilities.Add(new DoctorAvailability
        {
            DoctorId = doctorId,
            DayOfWeek = dayOfWeek,
            StartTime = startTime,
            EndTime = endTime
        });
        await _context.SaveChangesAsync();

        TempData["Success"] = "Müsaitlik aralığı eklendi.";
        return RedirectToAction(nameof(Availabilities), new { id = doctorId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int availabilityId, int doctorId)
    {
        var av = await _context.DoctorAvailabilities.FindAsync(availabilityId);
        if (av != null)
        {
            _context.DoctorAvailabilities.Remove(av);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Müsaitlik aralığı silindi.";
        }
        return RedirectToAction(nameof(Availabilities), new { id = doctorId });
    }

    private async Task PopulateFormListsAsync(DoctorFormViewModel model)
    {
        model.Clinics = await _context.Clinics
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
            .ToListAsync();

        model.AllServices = await _context.Services
            .OrderBy(s => s.Name)
            .Select(s => new SelectListItem { Value = s.Id.ToString(), Text = $"{s.Name} ({s.DurationMinutes} dk)" })
            .ToListAsync();
    }

    private async Task<string?> EnsureVetUserAsync(string? email, string fullName)
    {
        if (string.IsNullOrWhiteSpace(email)) return null;

        var normalizedEmail = email.Trim();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = normalizedEmail,
                Email = normalizedEmail,
                FullName = fullName,
                EmailConfirmed = true
            };
            var result = await _userManager.CreateAsync(user, "sau");
            if (!result.Succeeded) return null;
        }

        if (!await _userManager.IsInRoleAsync(user, AppRoles.Veteriner))
            await _userManager.AddToRoleAsync(user, AppRoles.Veteriner);

        return user.Id;
    }
}