using VetClinicApp.Web.Models.DTOs;
using VetClinicApp.Web.Models.Entities;

namespace VetClinicApp.Web.Services;

public interface IAppointmentService
{
    Task<ServiceResult<List<AvailableSlotDto>>> GetAvailableSlotsAsync(int serviceId, DateTime date);

    Task<ServiceResult<Appointment>> CreateAppointmentAsync(
        int petId,
        int doctorId,
        int serviceId,
        DateTime startDateTime,
        string currentUserId,
        bool isAdmin = false);

    Task<ServiceResult<Appointment>> UpdateStatusAsync(
        int appointmentId,
        AppointmentStatus newStatus,
        string currentUserId,
        bool isAdmin,
        string? examinationNotes = null);

    Task<List<ServiceReportDto>> GetServiceRevenueReportAsync();
}