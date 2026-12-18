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

        // Bu hizmeti verebilen hekimler
        var doctors = await _context.Doctors
            .Include(d => d.Clinic)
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
                // hekimin müsaitliği klinik saatlerini aşıyorsa klinik saatlerine göre kırpılır
                var startTod = av.StartTime;
                var endTod = av.EndTime;
                if (doctor.Clinic != null)
                {
                    if (startTod < doctor.Clinic.OpeningTime) startTod = doctor.Clinic.OpeningTime;
                    if (endTod > doctor.Clinic.ClosingTime) endTod = doctor.Clinic.ClosingTime;
                }

                var current = targetDate.Add(startTod);
                var windowEnd = targetDate.Add(endTod);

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

                    current = current.Add(duration);
                }
            }
        }

        return ServiceResult<List<AvailableSlotDto>>.Ok(slots);
    }

    /// <summary>
    /// Randevu oluşturma ve güncellemede ortak kullanılan kontroller.
    /// Hata yoksa null döner, varsa hata mesajını döner.
    /// </summary>
    private async Task<string?> CheckSlotAsync(Doctor doctor, Service service, DateTime startDateTime, int? excludeAppointmentId = null)
    {
        if (startDateTime <= DateTime.Now)
            return "Geçmiş bir tarih ve saat için randevu alınamaz.";

        if (!doctor.Services.Any(s => s.Id == service.Id))
            return $"{doctor.FullName} seçilen '{service.Name}' hizmetini vermemektedir.";

        var endDateTime = startDateTime.AddMinutes(service.DurationMinutes);
        var startTime = startDateTime.TimeOfDay;
        var endTime = endDateTime.TimeOfDay;

        if (endDateTime.Date != startDateTime.Date)
            return "Randevu aynı gün içinde bitmelidir.";

        // Klinik çalışma saatleri
        if (doctor.Clinic != null &&
            (startTime < doctor.Clinic.OpeningTime || endTime > doctor.Clinic.ClosingTime))
        {
            return $"Klinik {doctor.Clinic.OpeningTime:hh\\:mm} - {doctor.Clinic.ClosingTime:hh\\:mm} saatleri arasında hizmet vermektedir.";
        }

        // Hekimin müsaitlik saatleri
        bool withinAvailability = doctor.Availabilities.Any(av =>
            av.DayOfWeek == startDateTime.DayOfWeek &&
            startTime >= av.StartTime &&
            endTime <= av.EndTime);

        if (!withinAvailability)
            return "Seçilen saat aralığı veteriner hekimin çalışma saatleri dışındadır.";

        // Hizmet süresi dahil çakışma kontrolü (güncellemede randevunun kendisi hariç tutulur)
        bool hasConflict = await _context.Appointments.AnyAsync(a =>
            a.DoctorId == doctor.Id &&
            (excludeAppointmentId == null || a.Id != excludeAppointmentId) &&
            BlockingStatuses.Contains(a.Status) &&
            startDateTime < a.EndDateTime &&
            endDateTime > a.StartDateTime);

        if (hasConflict)
            return "Seçilen saat aralığında hekimin başka bir randevusu bulunmaktadır.";

        return null;
    }

    private Task<Doctor?> GetDoctorWithDetailsAsync(int doctorId)
    {
        return _context.Doctors
            .Include(d => d.Clinic)
            .Include(d => d.Services)
            .Include(d => d.Availabilities)
            .FirstOrDefaultAsync(d => d.Id == doctorId);
    }

    public async Task<ServiceResult<Appointment>> CreateAppointmentAsync(
        int petId,
        int doctorId,
        int serviceId,
        DateTime startDateTime,
        string currentUserId,
        bool isAdmin = false)
    {
        var pet = await _context.Pets.FindAsync(petId);
        if (pet == null)
            return ServiceResult<Appointment>.Fail("Evcil hayvan bulunamadı.");

        if (!isAdmin && pet.OwnerId != currentUserId)
            return ServiceResult<Appointment>.Fail("Sadece kendi evcil hayvanınız için randevu oluşturabilirsiniz.");

        var service = await _context.Services.FindAsync(serviceId);
        if (service == null)
            return ServiceResult<Appointment>.Fail("Seçilen hizmet bulunamadı.");

        var doctor = await GetDoctorWithDetailsAsync(doctorId);
        if (doctor == null)
            return ServiceResult<Appointment>.Fail("Seçilen veteriner hekim bulunamadı.");

        var error = await CheckSlotAsync(doctor, service, startDateTime);
        if (error != null)
            return ServiceResult<Appointment>.Fail(error);

        var appointment = new Appointment
        {
            PetId = petId,
            DoctorId = doctorId,
            ServiceId = serviceId,
            StartDateTime = startDateTime,
            EndDateTime = startDateTime.AddMinutes(service.DurationMinutes),
            DurationMinutes = service.DurationMinutes,
            Fee = service.Price,
            Status = AppointmentStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        return ServiceResult<Appointment>.Ok(appointment, "Randevu 'Bekliyor' durumunda oluşturuldu.");
    }

    public async Task<ServiceResult<Appointment>> RescheduleAsync(
        int appointmentId,
        int doctorId,
        DateTime newStartDateTime,
        string currentUserId,
        bool isAdmin)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment == null || appointment.Service == null)
            return ServiceResult<Appointment>.Fail("Randevu bulunamadı.");

        if (!isAdmin && appointment.Pet?.OwnerId != currentUserId)
            return ServiceResult<Appointment>.Fail("Bu randevuyu düzenleme yetkiniz yok.");

        if (appointment.Status != AppointmentStatus.Pending && appointment.Status != AppointmentStatus.Approved)
            return ServiceResult<Appointment>.Fail("Sadece bekleyen veya onaylanmış randevular düzenlenebilir.");

        var doctor = await GetDoctorWithDetailsAsync(doctorId);
        if (doctor == null)
            return ServiceResult<Appointment>.Fail("Seçilen veteriner hekim bulunamadı.");

        var error = await CheckSlotAsync(doctor, appointment.Service, newStartDateTime, appointment.Id);
        if (error != null)
            return ServiceResult<Appointment>.Fail(error);

        appointment.DoctorId = doctorId;
        appointment.StartDateTime = newStartDateTime;
        appointment.EndDateTime = newStartDateTime.AddMinutes(appointment.DurationMinutes);
        // saat değiştiği için randevu tekrar onaya düşer
        appointment.Status = AppointmentStatus.Pending;

        await _context.SaveChangesAsync();
        return ServiceResult<Appointment>.Ok(appointment, "Randevu güncellendi, tekrar onay bekliyor.");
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
            // Onay, ret ve tamamlama yalnızca Admin veya ilgili veteriner tarafından yapılabilir
            if (!isAdmin && !isAssignedDoctor)
                return ServiceResult<Appointment>.Fail("Bu işlem için yalnızca Admin veya ilgili veteriner hekim yetkilidir.");
        }

        // durum geçişleri: bitmiş/iptal olmuş randevunun durumu değiştirilemez
        if (appointment.Status is AppointmentStatus.Completed or AppointmentStatus.Cancelled or AppointmentStatus.Rejected)
            return ServiceResult<Appointment>.Fail("Bu randevu kapanmış, durumu değiştirilemez.");

        if (newStatus == AppointmentStatus.Completed && appointment.Status != AppointmentStatus.Approved)
            return ServiceResult<Appointment>.Fail("Sadece onaylanmış randevular tamamlanabilir.");

        appointment.Status = newStatus;

        if (!string.IsNullOrWhiteSpace(examinationNotes))
            appointment.ExaminationNotes = examinationNotes.Trim();

        await _context.SaveChangesAsync();
        return ServiceResult<Appointment>.Ok(appointment, "Randevu durumu güncellendi.");
    }

    public async Task<ServiceResult<bool>> DeleteAsync(int appointmentId, bool isAdmin)
    {
        if (!isAdmin)
            return ServiceResult<bool>.Fail("Randevu kaydını sadece Admin silebilir.");

        var appointment = await _context.Appointments.FindAsync(appointmentId);
        if (appointment == null)
            return ServiceResult<bool>.Fail("Randevu bulunamadı.");

        _context.Appointments.Remove(appointment);
        await _context.SaveChangesAsync();
        return ServiceResult<bool>.Ok(true, "Randevu kaydı silindi.");
    }

    public async Task<List<ServiceReportDto>> GetServiceRevenueReportAsync()
    {
        // SQLite decimal Sum desteklemediği için filtrelenmiş kayıtları bellekte grupluyoruz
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
