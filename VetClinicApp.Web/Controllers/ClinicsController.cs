using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicApp.Web.Data;
using VetClinicApp.Web.Models.Entities;

namespace VetClinicApp.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class ClinicsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ClinicsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var clinics = await _context.Clinics
            .Include(c => c.Services)
            .Include(c => c.Doctors)
            .OrderBy(c => c.Name)
            .ToListAsync();

        return View(clinics);
    }

    public IActionResult Create()
    {
        return View(new Clinic());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Address,PhoneNumber,OpeningTime,ClosingTime")] Clinic clinic)
    {
        if (clinic.ClosingTime <= clinic.OpeningTime)
            ModelState.AddModelError(nameof(Clinic.ClosingTime), "Kapanış saati açılış saatinden sonra olmalıdır.");

        if (!ModelState.IsValid)
            return View(clinic);

        _context.Clinics.Add(clinic);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"{clinic.Name} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var clinic = await _context.Clinics.FindAsync(id);
        if (clinic == null) return NotFound();
        return View(clinic);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Address,PhoneNumber,OpeningTime,ClosingTime")] Clinic formModel)
    {
        if (id != formModel.Id) return BadRequest();

        if (formModel.ClosingTime <= formModel.OpeningTime)
            ModelState.AddModelError(nameof(Clinic.ClosingTime), "Kapanış saati açılış saatinden sonra olmalıdır.");

        if (!ModelState.IsValid)
            return View(formModel);

        var clinic = await _context.Clinics.FindAsync(id);
        if (clinic == null) return NotFound();

        clinic.Name = formModel.Name;
        clinic.Address = formModel.Address;
        clinic.PhoneNumber = formModel.PhoneNumber;
        clinic.OpeningTime = formModel.OpeningTime;
        clinic.ClosingTime = formModel.ClosingTime;

        await _context.SaveChangesAsync();
        TempData["Success"] = $"{clinic.Name} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var clinic = await _context.Clinics.FindAsync(id);
        if (clinic == null) return NotFound();
        return View(clinic);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var clinic = await _context.Clinics
            .Include(c => c.Services)
            .Include(c => c.Doctors)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (clinic == null) return NotFound();

        if (clinic.Services.Any() || clinic.Doctors.Any())
        {
            TempData["Error"] = "Bu kliniğe bağlı hizmet veya hekim olduğu için silinemez. Önce onları kaldırın.";
            return RedirectToAction(nameof(Index));
        }

        _context.Clinics.Remove(clinic);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"{clinic.Name} silindi.";
        return RedirectToAction(nameof(Index));
    }
}
