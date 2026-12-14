using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinicApp.Web.Data;
using VetClinicApp.Web.Models.Entities;

namespace VetClinicApp.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class ServicesController : Controller
{
    private readonly ApplicationDbContext _context;

    public ServicesController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var services = await _context.Services
            .Include(s => s.Clinic)
            .OrderBy(s => s.Name)
            .ToListAsync();
        return View(services);
    }

    public async Task<IActionResult> Create()
    {
        ViewBag.Clinics = new SelectList(await _context.Clinics.ToListAsync(), "Id", "Name");
        return View(new Service { DurationMinutes = 30 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Description,DurationMinutes,Price,ClinicId")] Service service)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Clinics = new SelectList(await _context.Clinics.ToListAsync(), "Id", "Name", service.ClinicId);
            return View(service);
        }

        _context.Services.Add(service);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"'{service.Name}' hizmeti eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var service = await _context.Services.FindAsync(id);
        if (service == null) return NotFound();

        ViewBag.Clinics = new SelectList(await _context.Clinics.ToListAsync(), "Id", "Name", service.ClinicId);
        return View(service);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description,DurationMinutes,Price,ClinicId")] Service formModel)
    {
        if (id != formModel.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            ViewBag.Clinics = new SelectList(await _context.Clinics.ToListAsync(), "Id", "Name", formModel.ClinicId);
            return View(formModel);
        }

        var service = await _context.Services.FindAsync(id);
        if (service == null) return NotFound();

        service.Name = formModel.Name;
        service.Description = formModel.Description;
        service.DurationMinutes = formModel.DurationMinutes;
        service.Price = formModel.Price;
        service.ClinicId = formModel.ClinicId;

        await _context.SaveChangesAsync();
        TempData["Success"] = $"'{service.Name}' hizmeti güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var service = await _context.Services.Include(s => s.Clinic).FirstOrDefaultAsync(s => s.Id == id);
        if (service == null) return NotFound();
        return View(service);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var service = await _context.Services.FindAsync(id);
        if (service == null) return NotFound();

        bool hasAppointments = await _context.Appointments.AnyAsync(a => a.ServiceId == id);
        if (hasAppointments)
        {
            TempData["Error"] = "Bu hizmete bağlı randevular bulunduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _context.Services.Remove(service);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"'{service.Name}' hizmeti silindi.";
        return RedirectToAction(nameof(Index));
    }
}