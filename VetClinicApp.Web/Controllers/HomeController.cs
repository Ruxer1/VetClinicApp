using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicApp.Web.Data;
using VetClinicApp.Web.Mcp;
using VetClinicApp.Web.Models;

namespace VetClinicApp.Web.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ITimeLimitedDataProtector _protector;

    public HomeController(ApplicationDbContext context, IDataProtectionProvider dataProtectionProvider)
    {
        _context = context;
        _protector = dataProtectionProvider
            .CreateProtector(McpTokenAuthHandler.ProtectorPurpose)
            .ToTimeLimitedDataProtector();
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Clinic = await _context.Clinics.FirstOrDefaultAsync();
        ViewBag.Services = await _context.Services.OrderBy(s => s.Name).ToListAsync();
        ViewBag.Doctors = await _context.Doctors
            .Include(d => d.Services)
            .OrderBy(d => d.FullName)
            .ToListAsync();

        return View();
    }

    [Authorize]
    public IActionResult Mcp()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var token = _protector.Protect(userId, TimeSpan.FromDays(7));

        ViewBag.McpUrl = $"{Request.Scheme}://{Request.Host}/mcp";
        ViewBag.Token = token;
        ViewBag.AuthHeader = $"Bearer {token}";
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
