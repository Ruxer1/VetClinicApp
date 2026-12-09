using System.ComponentModel.DataAnnotations;

namespace VetClinicApp.Web.Models.Entities;

public class Pet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50)]
    public string Species { get; set; } = string.Empty; // Örn: Kedi, Köpek, Kuş

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(80)]
    public string Breed { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    public DateTime BirthDate { get; set; }

    [Required]
    [Range(0.1, 200, ErrorMessage = "Geçerli bir kilo giriniz.")]
    public double WeightKg { get; set; }

    [StringLength(300)]
    public string? PhotoUrl { get; set; }

    // Hayvan sahibi bağlantısı (ID tampering koruması için kritik)
    [Required]
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser? Owner { get; set; }

    // İlişkiler
    public ICollection<Vaccination> Vaccinations { get; set; } = new List<Vaccination>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}