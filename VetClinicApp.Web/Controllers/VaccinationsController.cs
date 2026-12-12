using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicApp.Web.Data;
using VetClinicApp.Web.Models.Entities;

namespace VetClinicApp.Web.Controllers;

[Authorize]
public class VaccinationsController : Controller
{
    private readonly ApplicationDbContext _context;

    public VaccinationsController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsStaff => User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Veteriner);

    // GET: /Vaccinations/Create?petId=5
    public async Task<IActionResult> Create(int petId)
    {
        var pet = await _context.Pets.FindAsync(petId);
        if (pet == null)
            return NotFound();

        if (!IsStaff && pet.OwnerId != CurrentUserId)
            return Forbid();

        ViewBag.PetName = pet.Name;
        return View(new Vaccination
        {
            PetId = petId,
            DateAdministered = DateTime.Today
        });
    }

    // POST: /Vaccinations/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("PetId,VaccineName,DateAdministered,NextDueDate,Notes")] Vaccination vaccination)
    {
        var pet = await _context.Pets.FindAsync(vaccination.PetId);
        if (pet == null)
            return NotFound();

        if (!IsStaff && pet.OwnerId != CurrentUserId)
            return Forbid();

        if (vaccination.NextDueDate.HasValue && vaccination.NextDueDate.Value < vaccination.DateAdministered)
            ModelState.AddModelError(nameof(Vaccination.NextDueDate), "Sonraki doz tarihi, yapılma tarihinden önce olamaz.");

        if (!ModelState.IsValid)
        {
            ViewBag.PetName = pet.Name;
            return View(vaccination);
        }

        _context.Vaccinations.Add(vaccination);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Aşı kaydı eklendi.";
        return RedirectToAction("Details", "Pets", new { id = vaccination.PetId });
    }

    // GET: /Vaccinations/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var vaccination = await _context.Vaccinations
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vaccination == null || vaccination.Pet == null)
            return NotFound();

        if (!IsStaff && vaccination.Pet.OwnerId != CurrentUserId)
            return Forbid();

        ViewBag.PetName = vaccination.Pet.Name;
        return View(vaccination);
    }

    // POST: /Vaccinations/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,PetId,VaccineName,DateAdministered,NextDueDate,Notes")] Vaccination formModel)
    {
        if (id != formModel.Id)
            return BadRequest();

        var vaccination = await _context.Vaccinations
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vaccination == null || vaccination.Pet == null)
            return NotFound();

        if (!IsStaff && vaccination.Pet.OwnerId != CurrentUserId)
            return Forbid();

        if (formModel.NextDueDate.HasValue && formModel.NextDueDate.Value < formModel.DateAdministered)
            ModelState.AddModelError(nameof(Vaccination.NextDueDate), "Sonraki doz tarihi, yapılma tarihinden önce olamaz.");

        if (!ModelState.IsValid)
        {
            ViewBag.PetName = vaccination.Pet.Name;
            return View(formModel);
        }

        vaccination.VaccineName = formModel.VaccineName;
        vaccination.DateAdministered = formModel.DateAdministered;
        vaccination.NextDueDate = formModel.NextDueDate;
        vaccination.Notes = formModel.Notes;

        await _context.SaveChangesAsync();

        TempData["Success"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Details", "Pets", new { id = vaccination.PetId });
    }

    // GET: /Vaccinations/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var vaccination = await _context.Vaccinations
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vaccination == null || vaccination.Pet == null)
            return NotFound();

        if (!IsStaff && vaccination.Pet.OwnerId != CurrentUserId)
            return Forbid();

        return View(vaccination);
    }

    // POST: /Vaccinations/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vaccination = await _context.Vaccinations
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vaccination == null || vaccination.Pet == null)
            return NotFound();

        if (!IsStaff && vaccination.Pet.OwnerId != CurrentUserId)
            return Forbid();

        int petId = vaccination.PetId;
        _context.Vaccinations.Remove(vaccination);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Aşı kaydı silindi.";
        return RedirectToAction("Details", "Pets", new { id = petId });
    }
}