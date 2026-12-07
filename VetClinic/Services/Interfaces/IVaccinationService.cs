using VetClinic.Common;
using VetClinic.Dtos;
using VetClinic.Models;

namespace VetClinic.Services.Interfaces;

public interface IVaccinationService
{
    Task<List<VaccinationRecord>> GetByPetAsync(int petId);
    Task<VaccinationRecord?> GetByIdAsync(int id);

    /// <summary>Geçmiş (yapılmış) ve yaklaşan (sonraki doz tarihi gelmemiş) aşıları döner.</summary>
    Task<PetVaccinationsDto?> GetScheduleAsync(int petId);

    Task<ServiceResult<VaccinationRecord>> CreateAsync(VaccinationRecord record);
    Task<ServiceResult> UpdateAsync(VaccinationRecord record);
    Task<ServiceResult> DeleteAsync(int id);
}
