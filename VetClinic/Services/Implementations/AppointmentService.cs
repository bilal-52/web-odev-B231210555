using Microsoft.EntityFrameworkCore;
using VetClinic.Common;
using VetClinic.Data;
using VetClinic.Dtos;
using VetClinic.Models;
using VetClinic.Services.Interfaces;

namespace VetClinic.Services.Implementations;

/// <summary>
/// Randevu iş kuralları. MVC, REST API ve MCP araçlarının hepsi randevu oluştururken
/// bu sınıfı kullanır; böylece çakışma kuralları tek bir yerde (CheckRules) yazılıdır.
/// </summary>
public class AppointmentService(ApplicationDbContext db) : IAppointmentService
{
    /// <summary>Boş saat listesinde slotlar arası adım (dakika).</summary>
    public const int SlotStepMinutes = 15;

    // ============================ SORGULAR ============================

    private IQueryable<Appointment> WithDetails() =>
        db.Appointments.AsNoTracking()
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.ServiceItem);

    public Task<List<Appointment>> GetAllAsync(AppointmentStatus? status = null) =>
        WithDetails()
            .Where(a => status == null || a.Status == status)
            .OrderByDescending(a => a.AppointmentDate).ThenBy(a => a.StartTime)
            .ToListAsync();

    public Task<List<Appointment>> GetByOwnerAsync(string ownerId) =>
        WithDetails()
            .Where(a => a.Pet!.OwnerId == ownerId)
            .OrderByDescending(a => a.AppointmentDate).ThenBy(a => a.StartTime)
            .ToListAsync();

    public Task<List<Appointment>> GetByPetAsync(int petId) =>
        WithDetails()
            .Where(a => a.PetId == petId)
            .OrderByDescending(a => a.AppointmentDate).ThenBy(a => a.StartTime)
            .ToListAsync();

    public Task<List<Appointment>> GetByVetUserAsync(string vetUserId, AppointmentStatus? status = null) =>
        WithDetails()
            .Where(a => a.Veterinarian!.UserId == vetUserId)
            .Where(a => status == null || a.Status == status)
            .OrderByDescending(a => a.AppointmentDate).ThenBy(a => a.StartTime)
            .ToListAsync();

    public Task<Appointment?> GetByIdAsync(int id) =>
        WithDetails().FirstOrDefaultAsync(a => a.Id == id);

    public bool CanAccess(Appointment appointment, string userId, bool isAdmin) =>
        isAdmin
        || appointment.Pet?.OwnerId == userId              // Üye: kendi hayvanının randevusu
        || appointment.Veterinarian?.UserId == userId;     // Veteriner: kendisine atanmış randevu

    // ============================ BOŞ SAATLER ============================

    public async Task<List<AvailableVetSlotsDto>> GetAvailableSlotsAsync(int serviceId, DateOnly date)
    {
        var service = await db.ServiceItems.AsNoTracking().FirstOrDefaultAsync(s => s.Id == serviceId);
        if (service is null) return new();

        // LINQ: yalnızca bu hizmeti verebilen hekimler
        var vets = await db.Veterinarians.AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.Services)
            .Include(v => v.Availabilities)
            .Where(v => v.Services.Any(s => s.Id == serviceId))
            .OrderBy(v => v.FullName)
            .ToListAsync();

        var vetIds = vets.Select(v => v.Id).ToList();

        // O günkü (reddedilmemiş) randevular tek sorguda çekilir
        var dayAppointments = await db.Appointments.AsNoTracking()
            .Where(a => vetIds.Contains(a.VeterinarianId)
                        && a.AppointmentDate == date
                        && a.Status != AppointmentStatus.Reddedildi)
            .ToListAsync();

        var result = new List<AvailableVetSlotsDto>();
        foreach (var vet in vets)
        {
            var existing = dayAppointments.Where(a => a.VeterinarianId == vet.Id).ToList();
            var slots = new List<TimeSlotDto>();

            foreach (var range in vet.Availabilities.Where(a => a.DayOfWeek == date.DayOfWeek).OrderBy(a => a.StartTime))
            {
                // Aralığın başından itibaren 15'er dakika ilerleyerek aday saatleri dene
                for (var start = range.StartTime; start < range.EndTime; start = start.AddMinutes(SlotStepMinutes))
                {
                    var end = start.AddMinutes(service.DurationMinutes);
                    if (CheckRules(vet, service, date, start, end, existing) is null)
                        slots.Add(new TimeSlotDto(start.ToHm(), end.ToHm()));

                    if (start.AddMinutes(SlotStepMinutes) <= start) break; // gece yarısı taşması koruması
                }
            }

            result.Add(new AvailableVetSlotsDto(
                vet.Id, vet.FullName, vet.Specialty, service.Name,
                service.DurationMinutes, service.Price, date.ToString("yyyy-MM-dd"), slots));
        }
        return result;
    }

    // ============================ OLUŞTURMA ============================

    public async Task<ServiceResult<Appointment>> CreateAsync(CreateAppointmentRequest request, string ownerId)
    {
        // IDOR: hayvan gerçekten bu kullanıcıya mı ait?
        var pet = await db.Pets.FirstOrDefaultAsync(p => p.Id == request.PetId && p.OwnerId == ownerId);
        if (pet is null)
            return ServiceResult<Appointment>.Fail("Evcil hayvan bulunamadı veya size ait değil.");

        var check = await ValidateSlotAsync(request, excludeAppointmentId: null);
        if (!check.Succeeded)
            return ServiceResult<Appointment>.Fail(check.Error!);

        var (service, endTime) = check.Value;
        var appointment = new Appointment
        {
            PetId = pet.Id,
            VeterinarianId = request.VeterinarianId!.Value,
            ServiceItemId = service.Id,
            AppointmentDate = request.AppointmentDate!.Value,
            StartTime = request.StartTime!.Value,
            EndTime = endTime,
            TotalPrice = service.Price,
            Status = AppointmentStatus.Bekliyor, // her randevu onay bekleyerek başlar
            CreatedAt = DateTime.Now
        };

        db.Appointments.Add(appointment);
        await db.SaveChangesAsync();
        return ServiceResult<Appointment>.Ok(appointment);
    }

    public async Task<ServiceResult> RescheduleAsync(int appointmentId, CreateAppointmentRequest request, string ownerId)
    {
        var appointment = await db.Appointments.Include(a => a.Pet).FirstOrDefaultAsync(a => a.Id == appointmentId);
        if (appointment is null || appointment.Pet!.OwnerId != ownerId)
            return ServiceResult.Fail("Randevu bulunamadı.");

        if (appointment.Status != AppointmentStatus.Bekliyor)
            return ServiceResult.Fail("Yalnızca 'Bekliyor' durumundaki randevular güncellenebilir.");

        if (!await db.Pets.AnyAsync(p => p.Id == request.PetId && p.OwnerId == ownerId))
            return ServiceResult.Fail("Evcil hayvan bulunamadı veya size ait değil.");

        var check = await ValidateSlotAsync(request, excludeAppointmentId: appointmentId);
        if (!check.Succeeded) return ServiceResult.Fail(check.Error!);

        var (service, endTime) = check.Value;
        appointment.PetId = request.PetId!.Value;
        appointment.VeterinarianId = request.VeterinarianId!.Value;
        appointment.ServiceItemId = service.Id;
        appointment.AppointmentDate = request.AppointmentDate!.Value;
        appointment.StartTime = request.StartTime!.Value;
        appointment.EndTime = endTime;
        appointment.TotalPrice = service.Price;

        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    /// <summary>Hekim/hizmet bilgisini yükler, mevcut randevuları çeker ve kuralları uygular.</summary>
    private async Task<ServiceResult<(ServiceItem Service, TimeOnly EndTime)>> ValidateSlotAsync(
        CreateAppointmentRequest request, int? excludeAppointmentId)
    {
        var service = await db.ServiceItems.AsNoTracking().FirstOrDefaultAsync(s => s.Id == request.ServiceItemId);
        if (service is null)
            return ServiceResult<(ServiceItem, TimeOnly)>.Fail("Seçilen hizmet bulunamadı.");

        var vet = await db.Veterinarians.AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.Services)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == request.VeterinarianId);
        if (vet is null)
            return ServiceResult<(ServiceItem, TimeOnly)>.Fail("Seçilen veteriner bulunamadı.");

        var date = request.AppointmentDate!.Value;
        var start = request.StartTime!.Value;
        var end = start.AddMinutes(service.DurationMinutes); // Bitiş = Başlangıç + hizmet süresi

        var existing = await db.Appointments.AsNoTracking()
            .Where(a => a.VeterinarianId == vet.Id
                        && a.AppointmentDate == date
                        && a.Status != AppointmentStatus.Reddedildi
                        && a.Id != excludeAppointmentId)
            .ToListAsync();

        var error = CheckRules(vet, service, date, start, end, existing);
        return error is null
            ? ServiceResult<(ServiceItem, TimeOnly)>.Ok((service, end))
            : ServiceResult<(ServiceItem, TimeOnly)>.Fail(error);
    }

    /// <summary>
    /// ÇAKIŞMA MOTORU — tüm randevu kuralları burada.
    /// Uygunsa null, değilse kullanıcıya gösterilecek Türkçe açıklama döner.
    /// </summary>
    private static string? CheckRules(Veterinarian vet, ServiceItem service, DateOnly date,
        TimeOnly start, TimeOnly end, IEnumerable<Appointment> existing)
    {
        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);
        var slotText = $"{start.ToHm()}-{end.ToHm()}";

        // 1) Hekim bu hizmeti veriyor mu?
        if (!vet.Services.Any(s => s.Id == service.Id))
            return $"{vet.FullName} '{service.Name}' hizmetini vermemektedir.";

        // 2) Geçmiş tarih/saat kontrolü
        if (date < today)
            return "Geçmiş bir tarihe randevu alınamaz.";
        if (date == today && start <= TimeOnly.FromDateTime(now))
            return "Geçmiş bir saate randevu alınamaz.";

        // 3) Hizmet süresi gece yarısını aşıyorsa TimeOnly başa döner
        if (end <= start)
            return "Seçilen saat ve hizmet süresi gün sonunu aşıyor.";

        // 4) Klinik çalışma saatleri
        var clinic = vet.Clinic!;
        if (start < clinic.OpeningTime || end > clinic.ClosingTime)
            return $"Seçilen aralık ({slotText}), klinik çalışma saatleri " +
                   $"({clinic.OpeningTime.ToHm()}-{clinic.ClosingTime.ToHm()}) dışındadır.";

        // 5) Hekimin o güne ait müsaitlik aralıkları
        var dayRanges = vet.Availabilities.Where(a => a.DayOfWeek == date.DayOfWeek).ToList();
        if (dayRanges.Count == 0)
            return $"{vet.FullName} {date.DayOfWeek.ToTr()} günleri çalışmamaktadır.";

        if (!dayRanges.Any(r => start >= r.StartTime && end <= r.EndTime))
        {
            var hours = string.Join(", ", dayRanges.OrderBy(r => r.StartTime)
                .Select(r => $"{r.StartTime.ToHm()}-{r.EndTime.ToHm()}"));
            return $"Seçilen aralık ({slotText}), {vet.FullName} için {date.DayOfWeek.ToTr()} " +
                   $"müsaitlik saatleri ({hours}) dışındadır. (Hizmet süresi: {service.DurationMinutes} dk)";
        }

        // 6) Diğer randevularla zaman çakışması: [start, end) ile [a.Start, a.End) kesişiyor mu?
        var conflict = existing.FirstOrDefault(a => start < a.EndTime && end > a.StartTime);
        if (conflict is not null)
            return $"{vet.FullName} için {date.ToTr()} tarihinde {conflict.StartTime.ToHm()}-{conflict.EndTime.ToHm()} " +
                   $"arasında başka bir randevu var. Seçilen aralık ({slotText}) bu randevuyla çakışıyor.";

        return null;
    }

    // ============================ ONAY AKIŞI ============================

    public async Task<ServiceResult> ApproveAsync(int id, string userId, bool isAdmin)
    {
        var (appointment, error) = await LoadForStaffAsync(id, userId, isAdmin);
        if (appointment is null) return ServiceResult.Fail(error!);

        if (appointment.Status != AppointmentStatus.Bekliyor)
            return ServiceResult.Fail("Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir.");

        appointment.Status = AppointmentStatus.Onaylandi;
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> RejectAsync(int id, string userId, bool isAdmin)
    {
        var (appointment, error) = await LoadForStaffAsync(id, userId, isAdmin);
        if (appointment is null) return ServiceResult.Fail(error!);

        if (appointment.Status is not (AppointmentStatus.Bekliyor or AppointmentStatus.Onaylandi))
            return ServiceResult.Fail("Yalnızca bekleyen veya onaylı randevular reddedilebilir.");

        appointment.Status = AppointmentStatus.Reddedildi;
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CompleteAsync(int id, string? examinationNote, string userId, bool isAdmin)
    {
        var (appointment, error) = await LoadForStaffAsync(id, userId, isAdmin);
        if (appointment is null) return ServiceResult.Fail(error!);

        if (appointment.Status != AppointmentStatus.Onaylandi)
            return ServiceResult.Fail("Yalnızca onaylanmış randevular tamamlanabilir.");

        appointment.Status = AppointmentStatus.Tamamlandi;
        appointment.ExaminationNote = examinationNote?.Trim();
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateNoteAsync(int id, string? examinationNote, string userId, bool isAdmin)
    {
        var (appointment, error) = await LoadForStaffAsync(id, userId, isAdmin);
        if (appointment is null) return ServiceResult.Fail(error!);

        if (appointment.Status != AppointmentStatus.Tamamlandi)
            return ServiceResult.Fail("Muayene notu yalnızca tamamlanmış randevulara girilebilir.");

        appointment.ExaminationNote = examinationNote?.Trim();
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id, string userId, bool isAdmin)
    {
        var appointment = await db.Appointments.Include(a => a.Pet).FirstOrDefaultAsync(a => a.Id == id);
        if (appointment is null) return ServiceResult.Fail("Randevu bulunamadı.");

        if (!isAdmin)
        {
            if (appointment.Pet!.OwnerId != userId)
                return ServiceResult.Fail("Randevu bulunamadı.");
            if (appointment.Status is AppointmentStatus.Tamamlandi or AppointmentStatus.Reddedildi)
                return ServiceResult.Fail("Tamamlanmış veya reddedilmiş randevular iptal edilemez.");
        }

        db.Appointments.Remove(appointment);
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    /// <summary>Admin her randevuda, Veteriner yalnızca kendi randevusunda işlem yapabilir.</summary>
    private async Task<(Appointment? Appointment, string? Error)> LoadForStaffAsync(int id, string userId, bool isAdmin)
    {
        var appointment = await db.Appointments.Include(a => a.Veterinarian).FirstOrDefaultAsync(a => a.Id == id);
        if (appointment is null) return (null, "Randevu bulunamadı.");

        if (!isAdmin && appointment.Veterinarian!.UserId != userId)
            return (null, "Bu randevu üzerinde işlem yetkiniz yok.");

        return (appointment, null);
    }
}
