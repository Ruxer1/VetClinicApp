using Microsoft.EntityFrameworkCore;
using VetClinicApp.Web.Data;
using VetClinicApp.Web.Models.DTOs;
using VetClinicApp.Web.Models.Entities;

namespace VetClinicApp.Web.Services;

public class PetService : IPetService
{
    private readonly ApplicationDbContext _context;

    public PetService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<VaccinationScheduleDto>> GetVaccinationScheduleByIdAsync(
        int petId, string currentUserId, bool isAdmin = false)
    {
        var pet = await _context.Pets
            .Include(p => p.Vaccinations)
            .FirstOrDefaultAsync(p => p.Id == petId);

        if (pet == null)
            return ServiceResult<VaccinationScheduleDto>.Fail("Evcil hayvan bulunamadı.");

        if (!isAdmin && pet.OwnerId != currentUserId)
            return ServiceResult<VaccinationScheduleDto>.Fail("Bu evcil hayvanın aşı kayıtlarını görüntüleme yetkiniz yok.");

        return ServiceResult<VaccinationScheduleDto>.Ok(MapToScheduleDto(pet));
    }

    public async Task<ServiceResult<VaccinationScheduleDto>> GetVaccinationScheduleByNameAsync(
        string petName, string currentUserId, bool isAdmin = false)
    {
        if (string.IsNullOrWhiteSpace(petName))
            return ServiceResult<VaccinationScheduleDto>.Fail("Evcil hayvan adı boş olamaz.");

        var normalized = petName.Trim().ToLower();

        var query = _context.Pets
            .Include(p => p.Vaccinations)
            .Where(p => p.Name.ToLower() == normalized);

        if (!isAdmin)
            query = query.Where(p => p.OwnerId == currentUserId);

        var pet = await query.FirstOrDefaultAsync();
        if (pet == null)
            return ServiceResult<VaccinationScheduleDto>.Fail($"'{petName}' adlı evcil hayvan bulunamadı.");

        return ServiceResult<VaccinationScheduleDto>.Ok(MapToScheduleDto(pet));
    }

    private static VaccinationScheduleDto MapToScheduleDto(Pet pet)
    {
        var today = DateTime.Today;

        var items = pet.Vaccinations
            .OrderByDescending(v => v.DateAdministered)
            .Select(v => new VaccinationItemDto
            {
                Id = v.Id,
                VaccineName = v.VaccineName,
                DateAdministered = v.DateAdministered,
                NextDueDate = v.NextDueDate,
                Notes = v.Notes
            })
            .ToList();

        return new VaccinationScheduleDto
        {
            PetId = pet.Id,
            PetName = pet.Name,
            Species = pet.Species,
            PastVaccinations = items,
            UpcomingVaccinations = items
                .Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value.Date >= today)
                .OrderBy(v => v.NextDueDate)
                .ToList()
        };
    }
}