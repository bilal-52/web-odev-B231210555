using Microsoft.EntityFrameworkCore;
using VetClinic.Common;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Services.Interfaces;

namespace VetClinic.Services.Implementations;

public class PetService(ApplicationDbContext db, IWebHostEnvironment env) : IPetService
{
    private const long MaxPhotoBytes = 2 * 1024 * 1024; // 2 MB
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];

    public Task<List<Pet>> GetByOwnerAsync(string ownerId) =>
        db.Pets.AsNoTracking()
            .Where(p => p.OwnerId == ownerId)
            .OrderBy(p => p.Name)
            .ToListAsync();

    public Task<List<Pet>> GetAllAsync() =>
        db.Pets.AsNoTracking()
            .Include(p => p.Owner)
            .OrderBy(p => p.Name)
            .ToListAsync();

    public Task<List<Pet>> GetByVetUserAsync(string vetUserId) =>
        db.Pets.AsNoTracking()
            .Include(p => p.Owner)
            .Where(p => p.Appointments.Any(a => a.Veterinarian!.UserId == vetUserId))
            .OrderBy(p => p.Name)
            .ToListAsync();

    public Task<Pet?> GetByIdAsync(int id) =>
        db.Pets.AsNoTracking()
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == id);

    public async Task<Pet?> FindOwnedByNameAsync(string ownerId, string name)
    {
        // SQLite'ın lower() fonksiyonu Türkçe karakterleri (Ş, İ, Ç...) tanımadığı için
        // kullanıcının (az sayıdaki) hayvanlarını çekip karşılaştırmayı C# tarafında, Türkçe kültürle yapıyoruz.
        var pets = await GetByOwnerAsync(ownerId);
        var tr = new System.Globalization.CultureInfo("tr-TR");
        return pets.FirstOrDefault(p =>
            string.Compare(p.Name, name.Trim(), tr, System.Globalization.CompareOptions.IgnoreCase) == 0);
    }

    public async Task<bool> CanAccessAsync(int petId, string userId, bool isAdmin)
    {
        if (isAdmin) return true;

        return await db.Pets.AnyAsync(p => p.Id == petId &&
            (p.OwnerId == userId ||                                            // hayvanın sahibi
             p.Appointments.Any(a => a.Veterinarian!.UserId == userId)));      // randevusu olan hekim
    }

    public async Task<ServiceResult<Pet>> CreateAsync(Pet pet, IFormFile? photo)
    {
        var validation = Validate(pet, photo);
        if (validation is not null) return ServiceResult<Pet>.Fail(validation);

        if (photo is not null)
            pet.PhotoUrl = await SavePhotoAsync(photo);

        db.Pets.Add(pet);
        await db.SaveChangesAsync();
        return ServiceResult<Pet>.Ok(pet);
    }

    public async Task<ServiceResult> UpdateAsync(Pet pet, IFormFile? photo, string ownerId)
    {
        var entity = await db.Pets.FirstOrDefaultAsync(p => p.Id == pet.Id);
        if (entity is null || entity.OwnerId != ownerId)
            return ServiceResult.Fail("Evcil hayvan bulunamadı.");

        var validation = Validate(pet, photo);
        if (validation is not null) return ServiceResult.Fail(validation);

        entity.Name = pet.Name;
        entity.Species = pet.Species;
        entity.Breed = pet.Breed;
        entity.BirthDate = pet.BirthDate;
        entity.WeightKg = pet.WeightKg;

        if (photo is not null)
        {
            DeletePhoto(entity.PhotoUrl);
            entity.PhotoUrl = await SavePhotoAsync(photo);
        }

        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id, string ownerId, bool isAdmin)
    {
        var pet = await db.Pets.FirstOrDefaultAsync(p => p.Id == id);
        if (pet is null || (!isAdmin && pet.OwnerId != ownerId))
            return ServiceResult.Fail("Evcil hayvan bulunamadı.");

        DeletePhoto(pet.PhotoUrl);
        db.Pets.Remove(pet); // aşı kayıtları ve randevular cascade ile silinir
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    // ---------------- yardımcılar ----------------

    private static string? Validate(Pet pet, IFormFile? photo)
    {
        if (pet.BirthDate > DateOnly.FromDateTime(DateTime.Today))
            return "Doğum tarihi gelecekte olamaz.";

        if (photo is not null)
        {
            var ext = Path.GetExtension(photo.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
                return "Fotoğraf yalnızca JPG, PNG veya WEBP formatında olabilir.";
            if (photo.Length > MaxPhotoBytes)
                return "Fotoğraf boyutu en fazla 2 MB olabilir.";
        }
        return null;
    }

    private async Task<string> SavePhotoAsync(IFormFile photo)
    {
        var folder = Path.Combine(env.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(folder);

        // Kullanıcının verdiği dosya adı yerine rastgele ad (path traversal / çakışma önlemi)
        var fileName = $"{Guid.NewGuid():N}{Path.GetExtension(photo.FileName).ToLowerInvariant()}";
        await using var stream = File.Create(Path.Combine(folder, fileName));
        await photo.CopyToAsync(stream);

        return $"/uploads/pets/{fileName}";
    }

    private void DeletePhoto(string? photoUrl)
    {
        if (string.IsNullOrEmpty(photoUrl) || !photoUrl.StartsWith("/uploads/pets/")) return;

        var path = Path.Combine(env.WebRootPath, photoUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(path)) File.Delete(path);
    }
}
