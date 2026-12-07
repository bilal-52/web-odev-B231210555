using VetClinic.Common;
using VetClinic.Dtos;
using VetClinic.Models;
using VetClinic.ViewModels;

namespace VetClinic.Services.Interfaces;

/// <summary>Veteriner hekimler, verdikleri hizmetler ve haftalık müsaitlikleri.</summary>
public interface IVetService
{
    Task<List<Veterinarian>> GetAllAsync();
    Task<Veterinarian?> GetByIdAsync(int id);
    Task<Veterinarian?> GetByUserIdAsync(string userId);
    Task<List<VetDto>> GetVetDtosAsync();

    /// <summary>Yeni hekim + "Veteriner" rolünde giriş hesabı oluşturur.</summary>
    Task<ServiceResult<Veterinarian>> CreateAsync(VetFormViewModel model);
    Task<ServiceResult> UpdateAsync(VetFormViewModel model);
    Task<ServiceResult> DeleteAsync(int id);

    // ---- Müsaitlik ----
    Task<ServiceResult> AddAvailabilityAsync(VetAvailability availability);
    Task<ServiceResult> RemoveAvailabilityAsync(int availabilityId);
}
