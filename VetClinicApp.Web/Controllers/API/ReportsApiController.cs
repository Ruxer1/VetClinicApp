using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicApp.Web.Data;
using VetClinicApp.Web.Models.DTOs;
using VetClinicApp.Web.Services;

namespace VetClinicApp.Web.Controllers.Api;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = AppRoles.Admin)]
public class ReportsApiController : ControllerBase
{
    private readonly IAppointmentService _appointmentService;

    public ReportsApiController(IAppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    // GET: /api/reports/appointments-revenue
    [HttpGet("appointments-revenue")]
    public async Task<ActionResult<List<ServiceReportDto>>> GetAppointmentsRevenue()
    {
        var report = await _appointmentService.GetServiceRevenueReportAsync();
        return Ok(report);
    }
}