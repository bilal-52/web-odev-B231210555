using Microsoft.EntityFrameworkCore;
using VetClinic.Common;
using VetClinic.Data;
using VetClinic.Dtos;
using VetClinic.Models;
using VetClinic.Services.Interfaces;

namespace VetClinic.Services.Implementations;

public class VaccinationService(ApplicationDbContext db) : IVaccinationService
{
    public Task<List<VaccinationRecord>> GetByPetAsync(int petId) =>
        db.VaccinationRecords.AsNoTracking()
            .Where(v => v.PetId == petId)
            .OrderByDescending(v => v.AdministeredDate)
            .ToListAsync();

    public Task<VaccinationRecord?> GetByIdAsync(int id) =>
        db.VaccinationRecords.AsNoTracking()
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id);

    public async Task<PetVaccinationsDto?> GetScheduleAsync(int petId)
    {
        var pet = await db.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == petId);
        if (pet is null) return null;

        var today = DateOnly.FromDateTime(DateTime.Today);
        var records = await GetByPetAsync(petId);

        // Geçmiş: yapılmış tüm aşılar (en yeni üstte)
        var past = records
            .Where(r => r.AdministeredDate <= today)
            .OrderByDescending(r => r.AdministeredDate)
            .Select(r => ToDto(r, today))
            .ToList();

        // Yaklaşan: sonraki doz tarihi bugün veya ileride olanlar (en yakın üstte)
        var upcoming = records
            .Where(r => r.NextDueDate >= today)
            .OrderBy(r => r.NextDueDate)
            .Select(r => ToDto(r, today))
            .ToList();

        return new PetVaccinationsDto(pet.Id, pet.Name, pet.Species, past, upcoming);
    }

    public async Task<ServiceResult<VaccinationRecord>> CreateAsync(VaccinationRecord record)
    {
        var error = await ValidateAsync(record);
        if (error is not null) return ServiceResult<VaccinationRecord>.Fail(error);

        db.VaccinationRecords.Add(record);
        await db.SaveChangesAsync();
        return ServiceResult<VaccinationRecord>.Ok(record);
    }

    public async Task<ServiceResult> UpdateAsync(VaccinationRecord record)
    {
        var entity = await db.VaccinationRecords.FindAsync(record.Id);
        if (entity is null) return ServiceResult.Fail("Aşı kaydı bulunamadı.");

        record.PetId = entity.PetId; // hayvan değiştirilemez
        var error = await ValidateAsync(record);
        if (error is not null) return ServiceResult.Fail(error);

        entity.VaccineName = record.VaccineName;
        entity.AdministeredDate = record.AdministeredDate;
        entity.NextDueDate = record.NextDueDate;
        entity.Notes = record.Notes;

        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var entity = await db.VaccinationRecords.FindAsync(id);
        if (entity is null) return ServiceResult.Fail("Aşı kaydı bulunamadı.");

        db.VaccinationRecords.Remove(entity);
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private async Task<string?> ValidateAsync(VaccinationRecord record)
    {
        if (!await db.Pets.AnyAsync(p => p.Id == record.PetId))
            return "Evcil hayvan bulunamadı.";
        if (record.AdministeredDate > DateOnly.FromDateTime(DateTime.Today))
            return "Aşının yapıldığı tarih gelecekte olamaz.";
        if (record.NextDueDate <= record.AdministeredDate)
            return "Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.";
        return null;
    }

    private static VaccinationDto ToDto(VaccinationRecord r, DateOnly today) => new(
        r.Id,
        r.VaccineName,
        r.AdministeredDate.ToString("yyyy-MM-dd"),
        r.NextDueDate.ToString("yyyy-MM-dd"),
        r.NextDueDate.DayNumber - today.DayNumber,
        r.Notes);
}
