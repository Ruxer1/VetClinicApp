using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicApp.Web.Data;
using VetClinicApp.Web.Models.DTOs;
using VetClinicApp.Web.Services;

namespace VetClinicApp.Web.Controllers.Api;

[ApiController]
[Route("api/pets")]
[Authorize]
public class PetsApiController : ControllerBase
{
    private readonly IPetService _petService;

    public PetsApiController(IPetService petService)
    {
        _petService = petService;
    }

    // GET: /api/pets/1/vaccinations
    [HttpGet("{id:int}/vaccinations")]
    public async Task<ActionResult<VaccinationScheduleDto>> GetVaccinations(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        bool isStaff = User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Veteriner);

        var result = await _petService.GetVaccinationScheduleByIdAsync(id, userId, isStaff);
        if (!result.Success)
        {
            if (result.Message.Contains("yetkiniz", StringComparison.OrdinalIgnoreCase))
                return Forbid();

            return NotFound(new { message = result.Message });
        }

        return Ok(result.Data);
    }
}