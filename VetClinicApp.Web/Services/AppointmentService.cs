using Microsoft.EntityFrameworkCore;
using VetClinicApp.Web.Data;
using VetClinicApp.Web.Models.DTOs;
using VetClinicApp.Web.Models.Entities;

namespace VetClinicApp.Web.Services;

public class AppointmentService : IAppointmentService
{
    private readonly ApplicationDbContext _context;

    // Çakışma kontrolünde dolu kabul edilen randevu durumları
    private static readonly AppointmentStatus[] BlockingStatuses =
    {
        AppointmentStatus.Pending,
        AppointmentStatus.Approved,
        AppointmentStatus.Completed
    };

    public AppointmentService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<List<AvailableSlotDto>>> GetAvailableSlotsAsync(int serviceId, DateTime date)
    {
        var service = await _context.Services.FindAsync(serviceId);
        if (service == null)
            return ServiceResult<List<AvailableSlotDto>>.Fail("Seçilen hizmet bulunamadı.");

        var targetDate = date.Date;
        var dayOfWeek = targetDate.DayOfWeek;

        // Bu hizmeti verebilen ve ilgili günde müsaitliği tanımlı hekimleri getir
        var doctors = await _context.Doctors
            .Include(d => d.Services)
            .Include(d => d.Availabilities)
            .Where(d => d.Services.Any(s => s.Id == serviceId))
            .ToListAsync();

        var dayStart = targetDate;
        var dayEnd = targetDate.AddDays(1);

        var existingAppointments = await _context.Appointments
            .Where(a => a.StartDateTime >= dayStart
                     && a.StartDateTime < dayEnd
                     && BlockingStatuses.Contains(a.Status))
            .ToListAsync();

        var slots = new List<AvailableSlotDto>();
        var duration = TimeSpan.FromMinutes(service.DurationMinutes);

        foreach (var doctor in doctors)
        {
            var availabilities = doctor.Availabilities
                .Where(av => av.DayOfWeek == dayOfWeek)
                .OrderBy(av => av.StartTime);

            var doctorAppointments = existingAppointments
                .Where(a => a.DoctorId == doctor.Id)
                .ToList();

            foreach (var av in availabilities)
            {
                var current = targetDate.Add(av.StartTime);
                var windowEnd = targetDate.Add(av.EndTime);

                while (current.Add(duration) <= windowEnd)
                {
                    var slotEnd = current.Add(duration);

                    // Geçmiş saatleri listeleme
                    if (current > DateTime.Now)
                    {
                        bool hasConflict = doctorAppointments.Any(a =>
                            current < a.EndDateTime && slotEnd > a.StartDateTime);

                        if (!hasConflict)
                        {
                            slots.Add(new AvailableSlotDto
                            {
                                DoctorId = doctor.Id,
                                DoctorName = doctor.FullName,
                                Specialty = doctor.Specialty,
                                StartDateTime = current,
                                EndDateTime = slotEnd
                            });
                        }
                    }

                    // Bir sonraki slot başlangıcına geç
                    current = current.Add(duration);
                }
            }
        }

        return ServiceResult<List<AvailableSlotDto>>.Ok(slots);
    }

    public async Task<ServiceResult<Appointment>> CreateAppointmentAsync(
        int petId,
        int doctorId,
        int serviceId,
        DateTime startDateTime,
        string currentUserId,
        bool isAdmin = false)
    {
        if (startDateTime <= DateTime.Now)
            return ServiceResult<Appointment>.Fail("Geçmiş bir tarih ve saat için randevu alınamaz.");

        var pet = await _context.Pets.FindAsync(petId);
        if (pet == null)
            return ServiceResult<Appointment>.Fail("Evcil hayvan bulunamadı.");

        if (!isAdmin && pet.OwnerId != currentUserId)
            return ServiceResult<Appointment>.Fail("Sadece kendi evcil hayvanınız için randevu oluşturabilirsiniz.");

        var service = await _context.Services.FindAsync(serviceId);
        if (service == null)
            return ServiceResult<Appointment>.Fail("Seçilen hizmet bulunamadı.");

        var doctor = await _context.Doctors
            .Include(d => d.Services)
            .Include(d => d.Availabilities)
            .FirstOrDefaultAsync(d => d.Id == doctorId);

        if (doctor == null)
            return ServiceResult<Appointment>.Fail("Seçilen veteriner hekim bulunamadı.");

        if (!doctor.Services.Any(s => s.Id == serviceId))
            return ServiceResult<Appointment>.Fail($"{doctor.FullName} seçilen '{service.Name}' hizmetini vermemektedir.");

        var endDateTime = startDateTime.AddMinutes(service.DurationMinutes);
        var startTime = startDateTime.TimeOfDay;
        var endTime = endDateTime.TimeOfDay;

        // Hekimin çalışma/müsaitlik saatleri kontrolü
        bool withinAvailability = doctor.Availabilities.Any(av =>
            av.DayOfWeek == startDateTime.DayOfWeek &&
            startTime >= av.StartTime &&
            endTime <= av.EndTime);

        if (!withinAvailability)
            return ServiceResult<Appointment>.Fail("Seçilen saat aralığı veteriner hekimin çalışma saatleri dışındadır.");

        // Hizmet süresi dahil çakışma kontrolü
        bool hasConflict = await _context.Appointments.AnyAsync(a =>
            a.DoctorId == doctorId &&
            BlockingStatuses.Contains(a.Status) &&
            startDateTime < a.EndDateTime &&
            endDateTime > a.StartDateTime);

        if (hasConflict)
            return ServiceResult<Appointment>.Fail("Seçilen saat aralığında hekimin başka bir randevusu bulunmaktadır.");

        var appointment = new Appointment
        {
            PetId = petId,
            DoctorId = doctorId,
            ServiceId = serviceId,
            StartDateTime = startDateTime,
            EndDateTime = endDateTime,
            DurationMinutes = service.DurationMinutes,
            Fee = service.Price,
            Status = AppointmentStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        return ServiceResult<Appointment>.Ok(appointment, "Randevu 'Bekliyor' durumunda oluşturuldu.");
    }

    public async Task<ServiceResult<Appointment>> UpdateStatusAsync(
        int appointmentId,
        AppointmentStatus newStatus,
        string currentUserId,
        bool isAdmin,
        string? examinationNotes = null)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Doctor)
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment == null)
            return ServiceResult<Appointment>.Fail("Randevu bulunamadı.");

        bool isAssignedDoctor = appointment.Doctor?.UserId == currentUserId;
        bool isPetOwner = appointment.Pet?.OwnerId == currentUserId;

        if (newStatus == AppointmentStatus.Cancelled)
        {
            if (!isAdmin && !isPetOwner && !isAssignedDoctor)
                return ServiceResult<Appointment>.Fail("Bu randevuyu iptal etme yetkiniz yok.");
        }
        else
        {
            // Onay, ret ve tamamlama (muayene notu) yalnızca Admin veya ilgili veteriner tarafından yapılabilir
            if (!isAdmin && !isAssignedDoctor)
                return ServiceResult<Appointment>.Fail("Bu işlem için yalnızca Admin veya ilgili veteriner hekim yetkilidir.");
        }

        appointment.Status = newStatus;

        if (!string.IsNullOrWhiteSpace(examinationNotes))
            appointment.ExaminationNotes = examinationNotes.Trim();

        await _context.SaveChangesAsync();
        return ServiceResult<Appointment>.Ok(appointment, "Randevu durumu güncellendi.");
    }

    public async Task<List<ServiceReportDto>> GetServiceRevenueReportAsync()
    {
        // SQLite decimal Sum sınırlamasından etkilenmemek için filtrelenmiş kayıtları bellek üzerinde grupluyoruz
        var validAppointments = await _context.Appointments
            .Include(a => a.Service)
            .Where(a => a.Status == AppointmentStatus.Approved || a.Status == AppointmentStatus.Completed)
            .ToListAsync();

        return validAppointments
            .GroupBy(a => new { a.ServiceId, ServiceName = a.Service?.Name ?? "Bilinmeyen Hizmet" })
            .Select(g => new ServiceReportDto
            {
                ServiceId = g.Key.ServiceId,
                ServiceName = g.Key.ServiceName,
                AppointmentCount = g.Count(),
                TotalRevenue = g.Sum(x => x.Fee)
            })
            .OrderByDescending(r => r.TotalRevenue)
            .ToList();
    }
}