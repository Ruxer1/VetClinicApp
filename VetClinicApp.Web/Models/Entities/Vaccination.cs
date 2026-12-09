using System.ComponentModel.DataAnnotations;

namespace VetClinicApp.Web.Models.Entities;

public class Vaccination
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120)]
    public string VaccineName { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    public DateTime DateAdministered { get; set; }

    [DataType(DataType.Date)]
    public DateTime? NextDueDate { get; set; }

    [StringLength(300)]
    public string? Notes { get; set; }

    [Required]
    public int PetId { get; set; }
    public Pet? Pet { get; set; }
}