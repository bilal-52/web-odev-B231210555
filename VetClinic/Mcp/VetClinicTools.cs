using System.ComponentModel;
using System.Globalization;
using System.Text;
using ModelContextProtocol.Server;
using VetClinic.Common;
using VetClinic.Dtos;
using VetClinic.Services.Interfaces;

namespace VetClinic.Mcp;

/// <summary>
/// Yapay zekâ asistanlarının (Claude Desktop, VS Code, MCP Inspector) çağırabileceği araçlar.
/// Araçlar iş kuralı içermez; MVC ve REST API ile AYNI servis katmanını çağırır.
/// /mcp uç noktası RequireAuthorization ile korunduğu için burada kullanıcı her zaman doğrulanmıştır.
/// </summary>
[McpServerToolType]
public class VetClinicTools(
    IAppointmentService appointmentService,
    IPetService petService,
    IVaccinationService vaccinationService,
    IHttpContextAccessor httpContextAccessor)
{
    private string CurrentUserId =>
        httpContextAccessor.HttpContext?.User.GetUserId()
        ?? throw new UnauthorizedAccessException("Kimliği doğrulanmış kullanıcı bulunamadı.");

    // ------------------------------------------------------------------
    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Belirtilen hizmet ve tarih için o gün boş olan veteriner hekimleri ve boş randevu saatlerini listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet Id'si (ör. 1 = Genel Muayene)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde (ör. 2026-12-01)")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return "Tarih biçimi geçersiz. Lütfen yyyy-MM-dd biçiminde girin (ör. 2026-12-01).";

        var vets = await appointmentService.GetAvailableSlotsAsync(hizmetId, date);
        if (vets.Count == 0)
            return $"{hizmetId} numaralı hizmet bulunamadı veya bu hizmeti veren hekim yok.";

        var sb = new StringBuilder();
        sb.AppendLine($"{date.ToTrLong()} — {vets[0].ServiceName} ({vets[0].DurationMinutes} dk, {vets[0].Price.ToTl()})");
        foreach (var vet in vets)
        {
            sb.AppendLine();
            sb.AppendLine($"• {vet.VeterinarianName} (Id: {vet.VeterinarianId}, {vet.Specialty})");
            sb.AppendLine(vet.Slots.Count == 0
                ? "  Bu tarihte boş saat yok."
                : "  Boş saatler: " + string.Join(", ", vet.Slots.Select(s => s.StartTime)));
        }
        return sb.ToString();
    }

    // ------------------------------------------------------------------
    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Giriş yapmış kullanıcının evcil hayvanını adına göre bulur; geçmiş ve yaklaşan aşılarını döner.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı (ör. Pamuk)")] string hayvanAdi)
    {
        // Yalnızca kullanıcının KENDİ hayvanları arasında arama yapılır (veri izolasyonu)
        var pet = await petService.FindOwnedByNameAsync(CurrentUserId, hayvanAdi);
        if (pet is null)
            return $"'{hayvanAdi}' adında size ait bir evcil hayvan bulunamadı.";

        var schedule = await vaccinationService.GetScheduleAsync(pet.Id);
        if (schedule is null) return "Aşı bilgisi bulunamadı.";

        var sb = new StringBuilder();
        sb.AppendLine($"{schedule.PetName} ({schedule.Species}) aşı takvimi");

        sb.AppendLine().AppendLine("Yaklaşan aşılar:");
        if (schedule.Upcoming.Count == 0) sb.AppendLine("  Yaklaşan aşı yok.");
        foreach (var v in schedule.Upcoming)
            sb.AppendLine($"  • {v.VaccineName}: {FormatDate(v.NextDueDate)} ({v.DaysUntilNextDose} gün sonra)");

        sb.AppendLine().AppendLine("Geçmiş aşılar:");
        if (schedule.Past.Count == 0) sb.AppendLine("  Kayıtlı aşı yok.");
        foreach (var v in schedule.Past)
            sb.AppendLine($"  • {v.VaccineName}: {FormatDate(v.AdministeredDate)} tarihinde yapıldı, sonraki doz {FormatDate(v.NextDueDate)}" +
                          (string.IsNullOrWhiteSpace(v.Notes) ? "" : $" — {v.Notes}"));

        return sb.ToString();
    }

    // ------------------------------------------------------------------
    [McpServerTool(Name = "randevu_olustur", Destructive = false)]
    [Description("Giriş yapmış kullanıcının evcil hayvanı için 'Bekliyor' durumunda randevu oluşturur. " +
                 "Saat uygun değilse (çakışma, mesai dışı, hekim bu hizmeti vermiyor vb.) nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanın adı (ör. Pamuk)")] string hayvanAdi,
        [Description("Hizmet Id'si")] int hizmetId,
        [Description("Veteriner Id'si (uygun_saatler aracından öğrenilebilir)")] int veterinerId,
        [Description("Randevu tarihi ve saati, yyyy-MM-dd HH:mm biçiminde (ör. 2026-12-01 10:30)")] string tarihSaat)
    {
        if (!DateTime.TryParseExact(tarihSaat, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            return "Tarih/saat biçimi geçersiz. Lütfen yyyy-MM-dd HH:mm biçiminde girin (ör. 2026-12-01 10:30).";

        var userId = CurrentUserId;
        var pet = await petService.FindOwnedByNameAsync(userId, hayvanAdi);
        if (pet is null)
            return $"'{hayvanAdi}' adında size ait bir evcil hayvan bulunamadı.";

        // MVC ve REST API ile aynı çakışma motoru
        var result = await appointmentService.CreateAsync(new CreateAppointmentRequest
        {
            PetId = pet.Id,
            ServiceItemId = hizmetId,
            VeterinarianId = veterinerId,
            AppointmentDate = DateOnly.FromDateTime(dt),
            StartTime = TimeOnly.FromDateTime(dt)
        }, userId);

        if (!result.Succeeded)
            return $"Randevu oluşturulamadı: {result.Error}";

        var a = (await appointmentService.GetByIdAsync(result.Value!.Id))!;
        return $"Randevu oluşturuldu (No: {a.Id}). Durum: {a.Status.ToTr()}.\n" +
               $"{a.Pet!.Name} — {a.ServiceItem!.Name}, {a.Veterinarian!.FullName}\n" +
               $"{a.AppointmentDate.ToTrLong()} {a.StartTime.ToHm()}-{a.EndTime.ToHm()}, Ücret: {a.TotalPrice.ToTl()}\n" +
               "Randevu, hekim veya yönetici onayladığında kesinleşecektir.";
    }

    private static string FormatDate(string isoDate) =>
        DateOnly.ParseExact(isoDate, "yyyy-MM-dd", CultureInfo.InvariantCulture).ToTr();
}
