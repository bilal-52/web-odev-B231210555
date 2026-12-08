using VetClinic.Dtos;
using VetClinic.ViewModels;

namespace VetClinic.Services.Interfaces;

public interface IReportService
{
    /// <summary>Hizmet türüne göre randevu sayısı ve ciro (LINQ GroupBy).</summary>
    Task<List<ServiceReportDto>> GetServiceReportAsync();

    Task<DashboardViewModel> GetDashboardAsync();
}
