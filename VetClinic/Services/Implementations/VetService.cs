using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinic.Common;
using VetClinic.Data;
using VetClinic.Dtos;
using VetClinic.Models;
using VetClinic.Services.Interfaces;
using VetClinic.ViewModels;

namespace VetClinic.Services.Implementations;

public class VetService(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : IVetService
{
    public Task<List<Veterinarian>> GetAllAsync() =>
        db.Veterinarians.AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.Services)
            .Include(v => v.Availabilities)
            .Include(v => v.User)
            .OrderBy(v => v.FullName)
            .ToListAsync();

    public Task<Veterinarian?> GetByIdAsync(int id) =>
        db.Veterinarians.AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.Services)
            .Include(v => v.Availabilities)
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == id);

    public Task<Veterinarian?> GetByUserIdAsync(string userId) =>
        db.Veterinarians.AsNoTracking().FirstOrDefaultAsync(v => v.UserId == userId);

    /// <summary>GET /api/vets — LINQ projeksiyonu ile doğrudan DTO üretir.</summary>
    public Task<List<VetDto>> GetVetDtosAsync() =>
        db.Veterinarians.AsNoTracking()
            .OrderBy(v => v.FullName)
            .Select(v => new VetDto(
                v.Id,
                v.FullName,
                v.Specialty,
                v.Bio,
                v.Clinic!.Name,
                v.Services
                    .OrderBy(s => s.Name)
                    .Select(s => new ServiceSummaryDto(s.Id, s.Name, s.DurationMinutes, s.Price))
                    .ToList()))
            .ToListAsync();

    public async Task<ServiceResult<Veterinarian>> CreateAsync(VetFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
            return ServiceResult<Veterinarian>.Fail("Yeni hekim için şifre zorunludur.");

        if (await userManager.FindByEmailAsync(model.Email) is not null)
            return ServiceResult<Veterinarian>.Fail("Bu e-posta adresi zaten kullanılıyor.");

        // 1) Giriş hesabı (Identity kullanıcısı) oluştur ve Veteriner rolü ver
        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName,
            EmailConfirmed = true
        };
        var identityResult = await userManager.CreateAsync(user, model.Password);
        if (!identityResult.Succeeded)
            return ServiceResult<Veterinarian>.Fail(string.Join(" ", identityResult.Errors.Select(e => e.Description)));

        await userManager.AddToRoleAsync(user, Roles.Veteriner);

        // 2) Hekim profilini oluştur ve hizmetleri ata
        var vet = new Veterinarian
        {
            UserId = user.Id,
            FullName = model.FullName,
            Specialty = model.Specialty,
            Bio = model.Bio,
            ClinicId = model.ClinicId!.Value,
            Services = await db.ServiceItems.Where(s => model.SelectedServiceIds.Contains(s.Id)).ToListAsync()
        };
        db.Veterinarians.Add(vet);
        await db.SaveChangesAsync();

        return ServiceResult<Veterinarian>.Ok(vet);
    }

    public async Task<ServiceResult> UpdateAsync(VetFormViewModel model)
    {
        var vet = await db.Veterinarians
            .Include(v => v.Services)
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == model.Id);
        if (vet is null) return ServiceResult.Fail("Hekim bulunamadı.");

        vet.FullName = model.FullName;
        vet.Specialty = model.Specialty;
        vet.Bio = model.Bio;
        vet.ClinicId = model.ClinicId!.Value;

        // Hizmet atamalarını yeniden kur (çoka-çok)
        vet.Services.Clear();
        var services = await db.ServiceItems.Where(s => model.SelectedServiceIds.Contains(s.Id)).ToListAsync();
        foreach (var s in services) vet.Services.Add(s);

        if (vet.User is not null)
        {
            vet.User.FullName = model.FullName;
            // İsteğe bağlı şifre sıfırlama
            if (!string.IsNullOrWhiteSpace(model.Password))
            {
                var token = await userManager.GeneratePasswordResetTokenAsync(vet.User);
                var reset = await userManager.ResetPasswordAsync(vet.User, token, model.Password);
                if (!reset.Succeeded)
                    return ServiceResult.Fail(string.Join(" ", reset.Errors.Select(e => e.Description)));
            }
        }

        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var vet = await db.Veterinarians
            .Include(v => v.Services)
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null) return ServiceResult.Fail("Hekim bulunamadı.");

        if (await db.Appointments.AnyAsync(a => a.VeterinarianId == id))
            return ServiceResult.Fail("Bu hekime ait randevular bulunduğu için silinemez.");

        vet.Services.Clear();
        db.Veterinarians.Remove(vet); // müsaitlikler cascade ile silinir
        await db.SaveChangesAsync();

        // Hekimin giriş hesabını da kaldır
        if (vet.User is not null)
            await userManager.DeleteAsync(vet.User);

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> AddAvailabilityAsync(VetAvailability availability)
    {
        if (availability.EndTime <= availability.StartTime)
            return ServiceResult.Fail("Bitiş saati başlangıç saatinden sonra olmalıdır.");

        var vet = await db.Veterinarians.Include(v => v.Clinic)
            .FirstOrDefaultAsync(v => v.Id == availability.VeterinarianId);
        if (vet is null) return ServiceResult.Fail("Hekim bulunamadı.");

        if (availability.StartTime < vet.Clinic!.OpeningTime || availability.EndTime > vet.Clinic.ClosingTime)
            return ServiceResult.Fail(
                $"Müsaitlik, klinik çalışma saatleri ({vet.Clinic.OpeningTime.ToHm()} - {vet.Clinic.ClosingTime.ToHm()}) içinde olmalıdır.");

        // Aynı gün için çakışan bir aralık var mı?
        bool overlaps = await db.VetAvailabilities.AnyAsync(a =>
            a.VeterinarianId == availability.VeterinarianId &&
            a.DayOfWeek == availability.DayOfWeek &&
            availability.StartTime < a.EndTime && availability.EndTime > a.StartTime);
        if (overlaps)
            return ServiceResult.Fail("Bu gün için çakışan bir müsaitlik aralığı zaten tanımlı.");

        db.VetAvailabilities.Add(availability);
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> RemoveAvailabilityAsync(int availabilityId)
    {
        var entity = await db.VetAvailabilities.FindAsync(availabilityId);
        if (entity is null) return ServiceResult.Fail("Müsaitlik kaydı bulunamadı.");

        db.VetAvailabilities.Remove(entity);
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
