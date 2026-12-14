using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetClinicApp.Web.Models.ViewModels;

public class DoctorFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hekim adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150)]
    [Display(Name = "Uzmanlık Alanı")]
    public string Specialty { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Hakkında")]
    public string? Bio { get; set; }

    [Required]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
    [Display(Name = "Veteriner Giriş E-postası (İsteğe bağlı - varsayılan şifre: sau)")]
    public string? VetAccountEmail { get; set; }

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SelectedServiceIds { get; set; } = new();

    public List<SelectListItem> Clinics { get; set; } = new();
    public List<SelectListItem> AllServices { get; set; } = new();
}