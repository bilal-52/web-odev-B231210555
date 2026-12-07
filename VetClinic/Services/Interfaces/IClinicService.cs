using VetClinic.Common;
using VetClinic.Models;

namespace VetClinic.Services.Interfaces;

/// <summary>Klinik ve kliniğin sunduğu hizmetlerin (ServiceItem) yönetimi.</summary>
public interface IClinicService
{
    // ---- Klinik ----
    Task<List<Clinic>> GetAllClinicsAsync();
    Task<Clinic?> GetClinicByIdAsync(int id);
    Task<Clinic?> GetMainClinicAsync();
    Task<ServiceResult> CreateClinicAsync(Clinic clinic);
    Task<ServiceResult> UpdateClinicAsync(Clinic clinic);
    Task<ServiceResult> DeleteClinicAsync(int id);

    // ---- Hizmetler ----
    Task<List<ServiceItem>> GetAllServicesAsync();
    Task<ServiceItem?> GetServiceByIdAsync(int id);
    Task<ServiceResult> CreateServiceAsync(ServiceItem service);
    Task<ServiceResult> UpdateServiceAsync(ServiceItem service);
    Task<ServiceResult> DeleteServiceAsync(int id);
}
