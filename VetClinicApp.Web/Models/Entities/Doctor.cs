using System.ComponentModel.DataAnnotations;

namespace VetClinicApp.Web.Models.Entities;

public class Doctor
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hekim adı zorunludur.")]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150)]
    public string Specialty { get; set; } = string.Empty; // Örn: Küçük Hayvan, Cerrahi, Dermatoloji

    [StringLength(500)]
    public string? Bio { get; set; }

    // Klinik bağlantısı
    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    // Veteriner rolüyle giriş yapan hesap bağlantısı (kendi randevularını yönetmesi için)
    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    // İlişkiler
    public ICollection<Service> Services { get; set; } = new List<Service>();
    public ICollection<DoctorAvailability> Availabilities { get; set; } = new List<DoctorAvailability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}