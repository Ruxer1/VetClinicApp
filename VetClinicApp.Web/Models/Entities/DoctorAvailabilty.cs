using System.ComponentModel.DataAnnotations;

namespace VetClinicApp.Web.Models.Entities;

public class DoctorAvailability
{
    public int Id { get; set; }

    [Required]
    public int DoctorId { get; set; }
    public Doctor? Doctor { get; set; }

    [Required]
    public DayOfWeek DayOfWeek { get; set; }

    [Required]
    public TimeSpan StartTime { get; set; }

    [Required]
    public TimeSpan EndTime { get; set; }
}