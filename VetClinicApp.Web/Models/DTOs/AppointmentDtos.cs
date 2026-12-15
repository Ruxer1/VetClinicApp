using System.ComponentModel.DataAnnotations;

namespace VetClinicApp.Web.Models.DTOs;

public class CreateAppointmentRequestDto
{
    [Required]
    public int PetId { get; set; }

    [Required]
    public int DoctorId { get; set; }

    [Required]
    public int ServiceId { get; set; }

    [Required]
    public DateTime StartDateTime { get; set; }
}

public class AppointmentDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public DateTime StartDateTime { get; set; }
    public DateTime EndDateTime { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Fee { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? ExaminationNotes { get; set; }
}