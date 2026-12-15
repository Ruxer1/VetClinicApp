using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicApp.Web.Data;
using VetClinicApp.Web.Models.DTOs;
using VetClinicApp.Web.Services;

namespace VetClinicApp.Web.Controllers.Api;

[ApiController]
[Route("api/appointments")]
[Authorize]
public class AppointmentsApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IAppointmentService _appointmentService;

    public AppointmentsApiController(ApplicationDbContext context, IAppointmentService appointmentService)
    {
        _context = context;
        _appointmentService = appointmentService;
    }

    // GET: /api/appointments/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppointmentDto>> GetById(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        bool isAdmin = User.IsInRole(AppRoles.Admin);

        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Doctor)
            .Include(a => a.Service)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null)
            return NotFound(new { message = "Randevu bulunamadı." });

        bool isOwner = appointment.Pet?.OwnerId == userId;
        bool isAssignedVet = appointment.Doctor?.UserId == userId;

        if (!isAdmin && !isOwner && !isAssignedVet)
            return Forbid();

        return Ok(new AppointmentDto
        {
            Id = appointment.Id,
            PetId = appointment.PetId,
            PetName = appointment.Pet?.Name ?? string.Empty,
            DoctorId = appointment.DoctorId,
            DoctorName = appointment.Doctor?.FullName ?? string.Empty,
            ServiceId = appointment.ServiceId,
            ServiceName = appointment.Service?.Name ?? string.Empty,
            StartDateTime = appointment.StartDateTime,
            EndDateTime = appointment.EndDateTime,
            DurationMinutes = appointment.DurationMinutes,
            Fee = appointment.Fee,
            Status = appointment.Status.ToString(),
            ExaminationNotes = appointment.ExaminationNotes
        });
    }

    // POST: /api/appointments
    [HttpPost]
    public async Task<ActionResult<AppointmentDto>> Create([FromBody] CreateAppointmentRequestDto request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        bool isAdmin = User.IsInRole(AppRoles.Admin);

        var result = await _appointmentService.CreateAppointmentAsync(
            request.PetId,
            request.DoctorId,
            request.ServiceId,
            request.StartDateTime,
            userId,
            isAdmin);

        if (!result.Success)
            return BadRequest(new { message = result.Message });

        var created = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Doctor)
            .Include(a => a.Service)
            .FirstAsync(a => a.Id == result.Data!.Id);

        var dto = new AppointmentDto
        {
            Id = created.Id,
            PetId = created.PetId,
            PetName = created.Pet?.Name ?? string.Empty,
            DoctorId = created.DoctorId,
            DoctorName = created.Doctor?.FullName ?? string.Empty,
            ServiceId = created.ServiceId,
            ServiceName = created.Service?.Name ?? string.Empty,
            StartDateTime = created.StartDateTime,
            EndDateTime = created.EndDateTime,
            DurationMinutes = created.DurationMinutes,
            Fee = created.Fee,
            Status = created.Status.ToString(),
            ExaminationNotes = created.ExaminationNotes
        };

        return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
    }
}