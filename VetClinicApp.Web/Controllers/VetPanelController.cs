using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicApp.Web.Data;
using VetClinicApp.Web.Models.Entities;
using VetClinicApp.Web.Services;

namespace VetClinicApp.Web.Controllers;

[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
public class VetPanelController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IAppointmentService _appointmentService;

    public VetPanelController(ApplicationDbContext context, IAppointmentService appointmentService)
    {
        _context = context;
        _appointmentService = appointmentService;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsAdmin => User.IsInRole(AppRoles.Admin);

    // GET: /VetPanel
    public async Task<IActionResult> Index()
    {
        var query = _context.Appointments
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.Doctor)
            .Include(a => a.Service)
            .AsQueryable();

        // Veteriner sadece kendi randevularını görür; Admin hepsini görür
        if (!IsAdmin)
            query = query.Where(a => a.Doctor!.UserId == CurrentUserId);

        var appointments = await query
            .OrderBy(a => a.Status)
            .ThenByDescending(a => a.StartDateTime)
            .ToListAsync();

        return View(appointments);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var result = await _appointmentService.UpdateStatusAsync(id, AppointmentStatus.Approved, CurrentUserId, IsAdmin);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id)
    {
        var result = await _appointmentService.UpdateStatusAsync(id, AppointmentStatus.Rejected, CurrentUserId, IsAdmin);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // GET: /VetPanel/Complete/5
    public async Task<IActionResult> Complete(int id)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Doctor)
            .Include(a => a.Service)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null) return NotFound();

        if (!IsAdmin && appointment.Doctor?.UserId != CurrentUserId)
            return Forbid();

        return View(appointment);
    }

    // POST: /VetPanel/Complete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, string examinationNotes)
    {
        if (string.IsNullOrWhiteSpace(examinationNotes))
        {
            TempData["Error"] = "Lütfen muayene notu giriniz.";
            return RedirectToAction(nameof(Complete), new { id });
        }

        var result = await _appointmentService.UpdateStatusAsync(
            id,
            AppointmentStatus.Completed,
            CurrentUserId,
            IsAdmin,
            examinationNotes);

        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}