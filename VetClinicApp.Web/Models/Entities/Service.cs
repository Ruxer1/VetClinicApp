using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetClinicApp.Web.Models.Entities;

public class Service
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Required]
    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    public int DurationMinutes { get; set; }

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 100000, ErrorMessage = "Geçerli bir ücret giriniz.")]
    public decimal Price { get; set; }

    // Hangi kliniğe ait
    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    // Bu hizmeti verebilen hekimler (Çoka-Çok ilişki)
    public ICollection<Doctor> Doctors { get; set; } = new List<Doctor>();
}