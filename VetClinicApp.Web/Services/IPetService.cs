using VetClinicApp.Web.Models.DTOs;

namespace VetClinicApp.Web.Services;

public interface IPetService
{
    Task<ServiceResult<VaccinationScheduleDto>> GetVaccinationScheduleByIdAsync(int petId, string currentUserId, bool isAdmin = false);
    Task<ServiceResult<VaccinationScheduleDto>> GetVaccinationScheduleByNameAsync(string petName, string currentUserId, bool isAdmin = false);
}