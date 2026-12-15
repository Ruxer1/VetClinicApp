namespace VetClinicApp.Web.Models.DTOs;

public class DoctorDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public List<string> Services { get; set; } = new();
}