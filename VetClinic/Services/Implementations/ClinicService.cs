using Microsoft.EntityFrameworkCore;
using VetClinic.Common;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Services.Interfaces;

namespace VetClinic.Services.Implementations;

public class ClinicService(ApplicationDbContext db) : IClinicService
{
    // ======================= KLİNİK =======================

    public Task<List<Clinic>> GetAllClinicsAsync() =>
        db.Clinics.AsNoTracking()
            .Include(c => c.Services)
            .Include(c => c.Veterinarians)
            .OrderBy(c => c.Name)
            .ToListAsync();

    public Task<Clinic?> GetClinicByIdAsync(int id) =>
        db.Clinics.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);

    public Task<Clinic?> GetMainClinicAsync() =>
        db.Clinics.AsNoTracking().OrderBy(c => c.Id).FirstOrDefaultAsync();

    public async Task<ServiceResult> CreateClinicAsync(Clinic clinic)
    {
        if (clinic.ClosingTime <= clinic.OpeningTime)
            return ServiceResult.Fail("Kapanış saati açılış saatinden sonra olmalıdır.");

        db.Clinics.Add(clinic);
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateClinicAsync(Clinic clinic)
    {
        if (clinic.ClosingTime <= clinic.OpeningTime)
            return ServiceResult.Fail("Kapanış saati açılış saatinden sonra olmalıdır.");

        var entity = await db.Clinics.FindAsync(clinic.Id);
        if (entity is null) return ServiceResult.Fail("Klinik bulunamadı.");

        entity.Name = clinic.Name;
        entity.Address = clinic.Address;
        entity.Phone = clinic.Phone;
        entity.Email = clinic.Email;
        entity.OpeningTime = clinic.OpeningTime;
        entity.ClosingTime = clinic.ClosingTime;

        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteClinicAsync(int id)
    {
        var clinic = await db.Clinics.FindAsync(id);
        if (clinic is null) return ServiceResult.Fail("Klinik bulunamadı.");

        bool inUse = await db.ServiceItems.AnyAsync(s => s.ClinicId == id)
                     || await db.Veterinarians.AnyAsync(v => v.ClinicId == id);
        if (inUse)
            return ServiceResult.Fail("Bu kliniğe bağlı hizmet veya hekim bulunduğu için silinemez.");

        db.Clinics.Remove(clinic);
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    // ======================= HİZMETLER =======================

    public Task<List<ServiceItem>> GetAllServicesAsync() =>
        db.ServiceItems.AsNoTracking()
            .Include(s => s.Clinic)
            .Include(s => s.Veterinarians)
            .OrderBy(s => s.Name)
            .ToListAsync();

    public Task<ServiceItem?> GetServiceByIdAsync(int id) =>
        db.ServiceItems.AsNoTracking()
            .Include(s => s.Clinic)
            .Include(s => s.Veterinarians)
            .FirstOrDefaultAsync(s => s.Id == id);

    public async Task<ServiceResult> CreateServiceAsync(ServiceItem service)
    {
        if (!await db.Clinics.AnyAsync(c => c.Id == service.ClinicId))
            return ServiceResult.Fail("Seçilen klinik bulunamadı.");

        db.ServiceItems.Add(service);
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateServiceAsync(ServiceItem service)
    {
        var entity = await db.ServiceItems.FindAsync(service.Id);
        if (entity is null) return ServiceResult.Fail("Hizmet bulunamadı.");

        entity.Name = service.Name;
        entity.Description = service.Description;
        entity.DurationMinutes = service.DurationMinutes;
        entity.Price = service.Price;
        entity.ClinicId = service.ClinicId;

        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteServiceAsync(int id)
    {
        var service = await db.ServiceItems.Include(s => s.Veterinarians).FirstOrDefaultAsync(s => s.Id == id);
        if (service is null) return ServiceResult.Fail("Hizmet bulunamadı.");

        if (await db.Appointments.AnyAsync(a => a.ServiceItemId == id))
            return ServiceResult.Fail("Bu hizmete ait randevular bulunduğu için silinemez.");

        service.Veterinarians.Clear(); // çoka-çok ilişkileri temizle
        db.ServiceItems.Remove(service);
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
