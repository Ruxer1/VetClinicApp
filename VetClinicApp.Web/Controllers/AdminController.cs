using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicApp.Web.Data;
using VetClinicApp.Web.Models.Entities;

namespace VetClinicApp.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;

    public AdminController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.DoctorCount = await _context.Doctors.CountAsync();
        ViewBag.ServiceCount = await _context.Services.CountAsync();
        ViewBag.PetCount = await _context.Pets.CountAsync();
        ViewBag.PendingAppointmentCount = await _context.Appointments
            .CountAsync(a => a.Status == AppointmentStatus.Pending);

        return View();
    }
}