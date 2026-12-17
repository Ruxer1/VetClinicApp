using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using VetClinicApp.Web.Mcp;

namespace VetClinicApp.Web.Controllers.Api;

[ApiController]
[Route("api/mcp")]
[Authorize]
public class McpTokenApiController : ControllerBase
{
    private readonly ITimeLimitedDataProtector _protector;

    public McpTokenApiController(IDataProtectionProvider dataProtectionProvider)
    {
        _protector = dataProtectionProvider
            .CreateProtector(McpTokenAuthHandler.ProtectorPurpose)
            .ToTimeLimitedDataProtector();
    }

    // GET: /api/mcp/token
    [HttpGet("token")]
    public IActionResult GetMyToken()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var token = _protector.Protect(userId, TimeSpan.FromDays(7));

        return Ok(new
        {
            user = User.Identity?.Name,
            expiresInDays = 7,
            authorizationHeader = $"Bearer {token}",
            token
        });
    }
}