using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetClinicApp.Web.Models.Entities;

public enum AppointmentStatus
{
    Pending = 0,    // Bekliyor
    Approved = 1,   // Onaylandı
    Rejected = 2,   // Reddedildi
    Completed = 3,  // Tamamlandı
    Cancelled = 4   // İptal Edildi
}

public class Appointment
{
    public int Id { get; set; }

    [Required]
    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    [Required]
    public int DoctorId { get; set; }
    public Doctor? Doctor { get; set; }

    [Required]
    public int ServiceId { get; set; }
    public Service? Service { get; set; }

    [Required]
    public DateTime StartDateTime { get; set; }

    // Çakışma hesabı için hizmet süresi eklenerek hesaplanır
    [Required]
    public DateTime EndDateTime { get; set; }

    // Hizmet ücreti/süresi sonradan değişse bile eski randevu bozulmasın diye saklanır
    [Required]
    public int DurationMinutes { get; set; }

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Fee { get; set; }

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    // Tamamlanan randevu için hekimin gireceği muayene notu
    [StringLength(1000)]
    public string? ExaminationNotes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}