using VetClinic.Common;
using VetClinic.Models;

namespace VetClinic.Services.Interfaces;

public interface IPetService
{
    Task<List<Pet>> GetByOwnerAsync(string ownerId);
    Task<List<Pet>> GetAllAsync();

    /// <summary>Hekimin en az bir randevusu bulunan hayvanlar.</summary>
    Task<List<Pet>> GetByVetUserAsync(string vetUserId);

    Task<Pet?> GetByIdAsync(int id);

    /// <summary>Kullanıcının kendi hayvanını adına göre bulur (MCP aracı için).</summary>
    Task<Pet?> FindOwnedByNameAsync(string ownerId, string name);

    /// <summary>
    /// IDOR koruması: Admin her hayvanı, Üye yalnızca kendi hayvanını,
    /// Veteriner yalnızca kendisine randevusu olan hayvanı görebilir.
    /// </summary>
    Task<bool> CanAccessAsync(int petId, string userId, bool isAdmin);

    Task<ServiceResult<Pet>> CreateAsync(Pet pet, IFormFile? photo);
    Task<ServiceResult> UpdateAsync(Pet pet, IFormFile? photo, string ownerId);
    Task<ServiceResult> DeleteAsync(int id, string ownerId, bool isAdmin);
}
