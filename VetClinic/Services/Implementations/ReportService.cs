using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinic.Common;
using VetClinic.Data;
using VetClinic.Dtos;
using VetClinic.Models;
using VetClinic.Services.Interfaces;
using VetClinic.ViewModels;

namespace VetClinic.Services.Implementations;

public class ReportService(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : IReportService
{
    /// <summary>
    /// Hizmet türüne göre rapor (LINQ GroupBy → SQL GROUP BY).
    /// Randevu sayısına reddedilenler dahil edilmez; ciro yalnızca tamamlanan randevulardan hesaplanır.
    /// </summary>
    public async Task<List<ServiceReportDto>> GetServiceReportAsync()
    {
        var grouped = await db.Appointments.AsNoTracking()
            .Where(a => a.Status != AppointmentStatus.Reddedildi)
            .GroupBy(a => new { a.ServiceItemId, a.ServiceItem!.Name })
            .Select(g => new ServiceReportDto(
                g.Key.ServiceItemId,
                g.Key.Name,
                g.Count(),
                g.Count(a => a.Status == AppointmentStatus.Tamamlandi),
                g.Where(a => a.Status == AppointmentStatus.Tamamlandi).Sum(a => a.TotalPrice)))
            .ToListAsync();

        return grouped.OrderByDescending(r => r.TotalRevenue).ThenByDescending(r => r.AppointmentCount).ToList();
    }

    public async Task<DashboardViewModel> GetDashboardAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var report = await GetServiceReportAsync();

        return new DashboardViewModel
        {
            ClinicCount = await db.Clinics.CountAsync(),
            ServiceCount = await db.ServiceItems.CountAsync(),
            VetCount = await db.Veterinarians.CountAsync(),
            PetCount = await db.Pets.CountAsync(),
            MemberCount = (await userManager.GetUsersInRoleAsync(Roles.Uye)).Count,
            PendingCount = await db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Bekliyor),
            TodayCount = await db.Appointments.CountAsync(a => a.AppointmentDate == today && a.Status != AppointmentStatus.Reddedildi),
            TotalRevenue = report.Sum(r => r.TotalRevenue),
            ServiceReport = report,
            UpcomingAppointments = await db.Appointments.AsNoTracking()
                .Include(a => a.Pet).Include(a => a.Veterinarian).Include(a => a.ServiceItem)
                .Where(a => a.AppointmentDate >= today && a.Status != AppointmentStatus.Reddedildi)
                .OrderBy(a => a.AppointmentDate).ThenBy(a => a.StartTime)
                .Take(8)
                .ToListAsync()
        };
    }
}
