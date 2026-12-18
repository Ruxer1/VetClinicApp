using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetClinicApp.Web.Models.ViewModels;

// Randevu tarih/saat veya hekim değişikliği için
public class AppointmentEditViewModel
{
    public int Id { get; set; }

    // hizmet ve hayvan değiştirilemez, sadece bilgi olarak gösteriliyor
    public int ServiceId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Lütfen bir veteriner hekim seçiniz.")]
    [Display(Name = "Veteriner Hekim")]
    public int DoctorId { get; set; }

    [Required(ErrorMessage = "Lütfen tarih seçiniz.")]
    [DataType(DataType.Date)]
    [Display(Name = "Randevu Tarihi")]
    public DateTime AppointmentDate { get; set; }

    [Required(ErrorMessage = "Lütfen saat seçiniz.")]
    [Display(Name = "Randevu Saati")]
    public TimeSpan AppointmentTime { get; set; }

    public List<SelectListItem> Doctors { get; set; } = new();
}
