using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinicApp.Web.Data;
using VetClinicApp.Web.Models.Entities;
using VetClinicApp.Web.Models.ViewModels;
using VetClinicApp.Web.Services;

namespace VetClinicApp.Web.Controllers;

[Authorize]
public class AppointmentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IAppointmentService _appointmentService;

    public AppointmentsController(ApplicationDbContext context, IAppointmentService appointmentService)
    {
        _context = context;
        _appointmentService = appointmentService;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsAdmin => User.IsInRole(AppRoles.Admin);
    private bool IsVet => User.IsInRole(AppRoles.Veteriner);

    // GET: /Appointments
    public async Task<IActionResult> Index()
    {
        var query = _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Doctor)
            .Include(a => a.Service)
            .AsQueryable();

        if (IsAdmin)
        {
            // Admin tüm randevuları görür
        }
        else if (IsVet)
        {
            // Veteriner kendine atanan veya kendi hayvanlarına ait randevuları görür
            query = query.Where(a => a.Doctor!.UserId == CurrentUserId || a.Pet!.OwnerId == CurrentUserId);
        }
        else
        {
            // Üye yalnızca kendi evcil hayvanlarının randevularını görür
            query = query.Where(a => a.Pet!.OwnerId == CurrentUserId);
        }

        var appointments = await query
            .OrderByDescending(a => a.StartDateTime)
            .ToListAsync();

        return View(appointments);
    }

    // GET: /Appointments/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Doctor)
            .Include(a => a.Service)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null)
            return NotFound();

        bool isOwner = appointment.Pet?.OwnerId == CurrentUserId;
        bool isAssignedVet = appointment.Doctor?.UserId == CurrentUserId;

        // ID tampering koruması
        if (!IsAdmin && !isOwner && !isAssignedVet)
            return Forbid();

        return View(appointment);
    }

    // GET: /Appointments/Create
    public async Task<IActionResult> Create()
    {
        var model = new AppointmentCreateViewModel();
        await PopulateDropdownsAsync(model);
        return View(model);
    }

    // POST: /Appointments/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(model);
            return View(model);
        }

        var startDateTime = model.AppointmentDate.Date.Add(model.AppointmentTime);

        var result = await _appointmentService.CreateAppointmentAsync(
            model.PetId,
            model.DoctorId,
            model.ServiceId,
            startDateTime,
            CurrentUserId,
            IsAdmin);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            await PopulateDropdownsAsync(model);
            return View(model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // GET: /Appointments/GetAvailableSlots?serviceId=1&date=2026-12-15
    [HttpGet]
    public async Task<IActionResult> GetAvailableSlots(int serviceId, DateTime date)
    {
        var result = await _appointmentService.GetAvailableSlotsAsync(serviceId, date);
        if (!result.Success)
            return BadRequest(new { message = result.Message });

        var response = result.Data!.Select(s => new
        {
            doctorId = s.DoctorId,
            doctorName = s.DoctorName,
            specialty = s.Specialty,
            startTime = s.StartDateTime.ToString("HH:mm"),
            endTime = s.EndDateTime.ToString("HH:mm")
        });

        return Json(response);
    }

    // POST: /Appointments/Cancel/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _appointmentService.UpdateStatusAsync(
            id,
            AppointmentStatus.Cancelled,
            CurrentUserId,
            IsAdmin);

        if (!result.Success)
            TempData["Error"] = result.Message;
        else
            TempData["Success"] = "Randevu iptal edildi.";

        return RedirectToAction(nameof(Index));
    }

    // GET: /Appointments/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null)
            return NotFound();

        if (!IsAdmin && appointment.Pet?.OwnerId != CurrentUserId)
            return Forbid();

        if (appointment.Status != AppointmentStatus.Pending && appointment.Status != AppointmentStatus.Approved)
        {
            TempData["Error"] = "Sadece bekleyen veya onaylanmış randevular düzenlenebilir.";
            return RedirectToAction(nameof(Index));
        }

        var model = new AppointmentEditViewModel
        {
            Id = appointment.Id,
            ServiceId = appointment.ServiceId,
            PetName = appointment.Pet?.Name ?? "",
            ServiceName = appointment.Service?.Name ?? "",
            DoctorId = appointment.DoctorId,
            AppointmentDate = appointment.StartDateTime.Date,
            AppointmentTime = appointment.StartDateTime.TimeOfDay
        };
        await PopulateDoctorsAsync(model);
        return View(model);
    }

    // POST: /Appointments/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AppointmentEditViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        if (!ModelState.IsValid)
        {
            await PopulateDoctorsAsync(model);
            return View(model);
        }

        var newStart = model.AppointmentDate.Date.Add(model.AppointmentTime);
        var result = await _appointmentService.RescheduleAsync(id, model.DoctorId, newStart, CurrentUserId, IsAdmin);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            await PopulateDoctorsAsync(model);
            return View(model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // POST: /Appointments/Delete/5  (sadece admin)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _appointmentService.DeleteAsync(id, IsAdmin);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateDoctorsAsync(AppointmentEditViewModel model)
    {
        // sadece bu hizmeti verebilen hekimler listelenir
        model.Doctors = await _context.Doctors
            .Where(d => d.Services.Any(s => s.Id == model.ServiceId))
            .OrderBy(d => d.FullName)
            .Select(d => new SelectListItem
            {
                Value = d.Id.ToString(),
                Text = $"{d.FullName} - {d.Specialty}"
            })
            .ToListAsync();
    }

    private async Task PopulateDropdownsAsync(AppointmentCreateViewModel model)
    {
        var petsQuery = _context.Pets.AsQueryable();
        if (!IsAdmin)
            petsQuery = petsQuery.Where(p => p.OwnerId == CurrentUserId);

        model.Pets = await petsQuery
            .OrderBy(p => p.Name)
            .Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = $"{p.Name} ({p.Species})"
            })
            .ToListAsync();

        model.Services = await _context.Services
            .OrderBy(s => s.Name)
            .Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = $"{s.Name} ({s.DurationMinutes} dk - {s.Price:N2} ₺)"
            })
            .ToListAsync();

        model.Doctors = await _context.Doctors
            .OrderBy(d => d.FullName)
            .Select(d => new SelectListItem
            {
                Value = d.Id.ToString(),
                Text = $"{d.FullName} - {d.Specialty}"
            })
            .ToListAsync();
    }
}