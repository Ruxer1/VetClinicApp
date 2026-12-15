using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicApp.Web.Data;
using VetClinicApp.Web.Models.DTOs;
using VetClinicApp.Web.Services;

namespace VetClinicApp.Web.Controllers.Api;

[ApiController]
[Route("api/doctors")]
public class DoctorsApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IAppointmentService _appointmentService;

    public DoctorsApiController(ApplicationDbContext context, IAppointmentService appointmentService)
    {
        _context = context;
        _appointmentService = appointmentService;
    }

    // GET: /api/doctors?specialty=Cerrahi&serviceId=1
    [HttpGet]
    public async Task<ActionResult<List<DoctorDto>>> GetAll([FromQuery] string? specialty, [FromQuery] int? serviceId)
    {
        var query = _context.Doctors
            .Include(d => d.Clinic)
            .Include(d => d.Services)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(specialty))
        {
            var term = specialty.Trim().ToLower();
            query = query.Where(d => d.Specialty.ToLower().Contains(term));
        }

        if (serviceId.HasValue)
        {
            query = query.Where(d => d.Services.Any(s => s.Id == serviceId.Value));
        }

        var doctors = await query
            .OrderBy(d => d.FullName)
            .Select(d => new DoctorDto
            {
                Id = d.Id,
                FullName = d.FullName,
                Specialty = d.Specialty,
                Bio = d.Bio,
                ClinicName = d.Clinic != null ? d.Clinic.Name : string.Empty,
                Services = d.Services.Select(s => s.Name).ToList()
            })
            .ToListAsync();

        return Ok(doctors);
    }

    // GET: /api/doctors/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<DoctorDto>> GetById(int id)
    {
        var doctor = await _context.Doctors
            .Include(d => d.Clinic)
            .Include(d => d.Services)
            .Where(d => d.Id == id)
            .Select(d => new DoctorDto
            {
                Id = d.Id,
                FullName = d.FullName,
                Specialty = d.Specialty,
                Bio = d.Bio,
                ClinicName = d.Clinic != null ? d.Clinic.Name : string.Empty,
                Services = d.Services.Select(s => s.Name).ToList()
            })
            .FirstOrDefaultAsync();

        if (doctor == null)
            return NotFound(new { message = "Veteriner hekim bulunamadı." });

        return Ok(doctor);
    }

    // GET: /api/doctors/available?serviceId=1&date=2026-12-16
    [HttpGet("available")]
    public async Task<ActionResult<List<AvailableSlotDto>>> GetAvailable(
        [FromQuery] int serviceId,
        [FromQuery] DateTime? date)
    {
        if (serviceId <= 0 || !date.HasValue)
            return BadRequest(new { message = "Geçerli bir 'serviceId' ve 'date' (yyyy-MM-dd) parametresi gönderilmelidir." });

        var result = await _appointmentService.GetAvailableSlotsAsync(serviceId, date.Value);
        if (!result.Success)
            return NotFound(new { message = result.Message });

        return Ok(result.Data);
    }
}