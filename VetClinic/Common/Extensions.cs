using System.Globalization;
using System.Security.Claims;
using VetClinic.Models;

namespace VetClinic.Common;

/// <summary>Görünümlerde ve servislerde kullanılan küçük yardımcı metotlar.</summary>
public static class Extensions
{
    private static readonly CultureInfo Tr = new("tr-TR");

    public static string? GetUserId(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier);

    public static string ToTl(this decimal amount) => amount.ToString("N2", Tr) + " ₺";

    public static string ToTr(this DateOnly date) => date.ToString("dd.MM.yyyy");

    public static string ToTrLong(this DateOnly date) => date.ToString("d MMMM yyyy, dddd", Tr);

    public static string ToHm(this TimeOnly time) => time.ToString("HH:mm");

    public static string ToTr(this DayOfWeek day) => Tr.DateTimeFormat.GetDayName(day);

    public static string ToTr(this AppointmentStatus status) => status switch
    {
        AppointmentStatus.Bekliyor => "Bekliyor",
        AppointmentStatus.Onaylandi => "Onaylandı",
        AppointmentStatus.Reddedildi => "Reddedildi",
        AppointmentStatus.Tamamlandi => "Tamamlandı",
        _ => status.ToString()
    };

    public static string BadgeClass(this AppointmentStatus status) => status switch
    {
        AppointmentStatus.Bekliyor => "bg-warning text-dark",
        AppointmentStatus.Onaylandi => "bg-primary",
        AppointmentStatus.Reddedildi => "bg-danger",
        AppointmentStatus.Tamamlandi => "bg-success",
        _ => "bg-secondary"
    };

    /// <summary>Doğum tarihinden yaşı "2 yaş 3 ay" biçiminde hesaplar.</summary>
    public static string AgeText(this DateOnly birthDate)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        int months = (today.Year - birthDate.Year) * 12 + today.Month - birthDate.Month;
        if (today.Day < birthDate.Day) months--;
        if (months < 0) return "-";
        if (months < 12) return $"{months} ay";
        return months % 12 == 0 ? $"{months / 12} yaş" : $"{months / 12} yaş {months % 12} ay";
    }
}
