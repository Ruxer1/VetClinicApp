using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicApp.Web.Data;
using VetClinicApp.Web.Models.Entities;
using VetClinicApp.Web.Services;

namespace VetClinicApp.Web.Controllers;

[Authorize]
public class PetsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IPetService _petService;
    private readonly IWebHostEnvironment _env;

    public PetsController(ApplicationDbContext context, IPetService petService, IWebHostEnvironment env)
    {
        _context = context;
        _petService = petService;
        _env = env;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsStaff => User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Veteriner);

    // GET: /Pets
    public async Task<IActionResult> Index()
    {
        var query = _context.Pets
            .Include(p => p.Owner)
            .Include(p => p.Vaccinations)
            .AsQueryable();

        // Admin ve Veteriner tüm kayıtları, normal üye yalnızca kendi hayvanlarını görür
        if (!IsStaff)
            query = query.Where(p => p.OwnerId == CurrentUserId);

        var pets = await query.OrderBy(p => p.Name).ToListAsync();
        return View(pets);
    }

    // GET: /Pets/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var pet = await _context.Pets
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pet == null)
            return NotFound();

        if (!IsStaff && pet.OwnerId != CurrentUserId)
            return Forbid();

        var scheduleResult = await _petService.GetVaccinationScheduleByIdAsync(id, CurrentUserId, IsStaff);
        ViewBag.VaccinationSchedule = scheduleResult.Data;

        return View(pet);
    }

    // GET: /Pets/Create
    public IActionResult Create()
    {
        return View(new Pet { BirthDate = DateTime.Today.AddYears(-1) });
    }

    // POST: /Pets/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name,Species,Breed,BirthDate,WeightKg")] Pet pet,
        IFormFile? photoFile)
    {
        // OwnerId formdan değil, doğrudan oturum açan kullanıcıdan atanır
        pet.OwnerId = CurrentUserId;
        ModelState.Remove(nameof(Pet.OwnerId));

        if (pet.BirthDate > DateTime.Today)
            ModelState.AddModelError(nameof(Pet.BirthDate), "Doğum tarihi bugünden ileri olamaz.");

        if (!ModelState.IsValid)
            return View(pet);

        if (photoFile != null && photoFile.Length > 0)
        {
            var photoUrl = await SavePhotoAsync(photoFile);
            if (photoUrl == null)
            {
                ModelState.AddModelError(string.Empty, "Sadece .jpg, .jpeg, .png veya .webp formatında (en fazla 5 MB) fotoğraf yüklenebilir.");
                return View(pet);
            }
            pet.PhotoUrl = photoUrl;
        }

        _context.Pets.Add(pet);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"{pet.Name} başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Pets/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var pet = await _context.Pets.FindAsync(id);
        if (pet == null)
            return NotFound();

        if (!IsStaff && pet.OwnerId != CurrentUserId)
            return Forbid();

        return View(pet);
    }

    // POST: /Pets/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Name,Species,Breed,BirthDate,WeightKg")] Pet formModel,
        IFormFile? photoFile)
    {
        if (id != formModel.Id)
            return BadRequest();

        var pet = await _context.Pets.FindAsync(id);
        if (pet == null)
            return NotFound();

        if (!IsStaff && pet.OwnerId != CurrentUserId)
            return Forbid();

        ModelState.Remove(nameof(Pet.OwnerId));

        if (formModel.BirthDate > DateTime.Today)
            ModelState.AddModelError(nameof(Pet.BirthDate), "Doğum tarihi bugünden ileri olamaz.");

        if (!ModelState.IsValid)
        {
            formModel.PhotoUrl = pet.PhotoUrl;
            return View(formModel);
        }

        pet.Name = formModel.Name;
        pet.Species = formModel.Species;
        pet.Breed = formModel.Breed;
        pet.BirthDate = formModel.BirthDate;
        pet.WeightKg = formModel.WeightKg;

        if (photoFile != null && photoFile.Length > 0)
        {
            var photoUrl = await SavePhotoAsync(photoFile);
            if (photoUrl == null)
            {
                ModelState.AddModelError(string.Empty, "Sadece .jpg, .jpeg, .png veya .webp formatında (en fazla 5 MB) fotoğraf yüklenebilir.");
                formModel.PhotoUrl = pet.PhotoUrl;
                return View(formModel);
            }
            pet.PhotoUrl = photoUrl;
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = $"{pet.Name} bilgileri güncellendi.";
        return RedirectToAction(nameof(Details), new { id = pet.Id });
    }

    // GET: /Pets/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var pet = await _context.Pets.FindAsync(id);
        if (pet == null)
            return NotFound();

        if (!IsStaff && pet.OwnerId != CurrentUserId)
            return Forbid();

        return View(pet);
    }

    // POST: /Pets/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var pet = await _context.Pets
            .Include(p => p.Appointments)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pet == null)
            return NotFound();

        if (!IsStaff && pet.OwnerId != CurrentUserId)
            return Forbid();

        if (pet.Appointments.Any())
        {
            TempData["Error"] = "Bu evcil hayvana ait randevu kayıtları bulunduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _context.Pets.Remove(pet);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"{pet.Name} sistemden silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<string?> SavePhotoAsync(IFormFile photoFile)
    {
        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var ext = Path.GetExtension(photoFile.FileName).ToLowerInvariant();

        if (!allowedExtensions.Contains(ext) || photoFile.Length > 5 * 1024 * 1024)
            return null;

        var uploadDir = Path.Combine(_env.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(uploadDir);

        var fileName = $"{Guid.NewGuid()}{ext}";
        var filePath = Path.Combine(uploadDir, fileName);

        using var stream = new FileStream(filePath, FileMode.Create);
        await photoFile.CopyToAsync(stream);

        return $"/uploads/pets/{fileName}";
    }
}