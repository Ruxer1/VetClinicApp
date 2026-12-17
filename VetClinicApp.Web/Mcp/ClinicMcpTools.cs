using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using ModelContextProtocol.Server;
using VetClinicApp.Web.Data;
using VetClinicApp.Web.Services;

namespace VetClinicApp.Web.Mcp;

[McpServerToolType]
public class ClinicMcpTools
{
    private readonly IAppointmentService _appointmentService;
    private readonly IPetService _petService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public ClinicMcpTools(
        IAppointmentService appointmentService,
        IPetService petService,
        IHttpContextAccessor httpContextAccessor)
    {
        _appointmentService = appointmentService;
        _petService = petService;
        _httpContextAccessor = httpContextAccessor;
    }

    private (string? UserId, bool IsAdmin) GetCurrentUser()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = user?.IsInRole(AppRoles.Admin) ?? false;
        return (userId, isAdmin);
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Seçilen hizmet ve tarih (yyyy-MM-dd) için boş olan veteriner hekim ve saat aralıklarını listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet ID (ör. 1: Genel Muayene)")] int hizmetId,
        [Description("Randevu tarihi (yyyy-MM-dd formatında, ör. 2026-12-21)")] string tarih)
    {
        if (!DateTime.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
            return JsonSerializer.Serialize(new { success = false, message = "Tarih 'yyyy-MM-dd' formatında olmalıdır (ör. 2026-12-21)." }, JsonOptions);

        var result = await _appointmentService.GetAvailableSlotsAsync(hizmetId, parsedDate);
        if (!result.Success)
            return JsonSerializer.Serialize(new { success = false, message = result.Message }, JsonOptions);

        return JsonSerializer.Serialize(new
        {
            success = true,
            date = parsedDate.ToString("yyyy-MM-dd"),
            availableSlotCount = result.Data!.Count,
            slots = result.Data.Select(s => new
            {
                s.DoctorId,
                s.DoctorName,
                s.Specialty,
                startTime = s.StartDateTime.ToString("yyyy-MM-dd HH:mm"),
                endTime = s.EndDateTime.ToString("yyyy-MM-dd HH:mm")
            })
        }, JsonOptions);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Giriş yapmış kullanıcının belirtilen isimdeki evcil hayvanının geçmiş ve yaklaşan aşılarını döndürür.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı (ör. Pamuk)")] string hayvanAdi)
    {
        var (userId, isAdmin) = GetCurrentUser();
        if (string.IsNullOrEmpty(userId))
            return JsonSerializer.Serialize(new { success = false, message = "Yetkisiz erişim." }, JsonOptions);

        var result = await _petService.GetVaccinationScheduleByNameAsync(hayvanAdi, userId, isAdmin);
        if (!result.Success)
            return JsonSerializer.Serialize(new { success = false, message = result.Message }, JsonOptions);

        return JsonSerializer.Serialize(new { success = true, data = result.Data }, JsonOptions);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Belirtilen evcil hayvan, hekim, hizmet ve tarih-saat için 'Bekliyor' durumunda randevu oluşturur; çakışma veya kural ihlali varsa nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvan ID")] int hayvanId,
        [Description("Veteriner hekim ID")] int hekimId,
        [Description("Hizmet ID")] int hizmetId,
        [Description("Başlangıç tarih ve saati (yyyy-MM-dd HH:mm formatında, ör. 2026-12-21 10:00)")] string tarihSaat)
    {
        var (userId, isAdmin) = GetCurrentUser();
        if (string.IsNullOrEmpty(userId))
            return JsonSerializer.Serialize(new { success = false, message = "Yetkisiz erişim." }, JsonOptions);

        if (!DateTime.TryParseExact(
                tarihSaat,
                new[] { "yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss" },
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var startDateTime))
        {
            return JsonSerializer.Serialize(new { success = false, message = "Tarih-saat 'yyyy-MM-dd HH:mm' formatında olmalıdır (ör. 2026-12-21 10:00)." }, JsonOptions);
        }

        var result = await _appointmentService.CreateAppointmentAsync(
            hayvanId, hekimId, hizmetId, startDateTime, userId, isAdmin);

        if (!result.Success)
            return JsonSerializer.Serialize(new { success = false, message = result.Message }, JsonOptions);

        var app = result.Data!;
        return JsonSerializer.Serialize(new
        {
            success = true,
            message = result.Message,
            appointment = new
            {
                app.Id,
                app.PetId,
                app.DoctorId,
                app.ServiceId,
                startDateTime = app.StartDateTime.ToString("yyyy-MM-dd HH:mm"),
                endDateTime = app.EndDateTime.ToString("yyyy-MM-dd HH:mm"),
                app.DurationMinutes,
                app.Fee,
                status = app.Status.ToString()
            }
        }, JsonOptions);
    }
}