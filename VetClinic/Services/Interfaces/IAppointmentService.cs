using VetClinic.Common;
using VetClinic.Dtos;
using VetClinic.Models;

namespace VetClinic.Services.Interfaces;

/// <summary>Randevu oluşturma, çakışma kontrolü ve onay akışı.</summary>
public interface IAppointmentService
{
    Task<List<Appointment>> GetAllAsync(AppointmentStatus? status = null);
    Task<List<Appointment>> GetByOwnerAsync(string ownerId);
    Task<List<Appointment>> GetByPetAsync(int petId);
    Task<List<Appointment>> GetByVetUserAsync(string vetUserId, AppointmentStatus? status = null);
    Task<Appointment?> GetByIdAsync(int id);

    /// <summary>IDOR koruması: Admin hepsini, Üye kendi hayvanının, Veteriner kendisine atanmış randevuyu görebilir.</summary>
    bool CanAccess(Appointment appointment, string userId, bool isAdmin);

    /// <summary>Belirtilen hizmeti veren hekimlerin o tarihteki boş saatlerini hesaplar.</summary>
    Task<List<AvailableVetSlotsDto>> GetAvailableSlotsAsync(int serviceId, DateOnly date);

    /// <summary>Çakışma motorunu çalıştırır; uygunsa "Bekliyor" durumunda randevu oluşturur.</summary>
    Task<ServiceResult<Appointment>> CreateAsync(CreateAppointmentRequest request, string ownerId);

    /// <summary>Bekleyen randevunun tarih/saat/hekim bilgisini günceller (çakışma kontrolü ile).</summary>
    Task<ServiceResult> RescheduleAsync(int appointmentId, CreateAppointmentRequest request, string ownerId);

    Task<ServiceResult> ApproveAsync(int id, string userId, bool isAdmin);
    Task<ServiceResult> RejectAsync(int id, string userId, bool isAdmin);
    Task<ServiceResult> CompleteAsync(int id, string? examinationNote, string userId, bool isAdmin);
    Task<ServiceResult> UpdateNoteAsync(int id, string? examinationNote, string userId, bool isAdmin);

    /// <summary>Üye kendi bekleyen/onaylı randevusunu iptal eder; Admin her randevuyu silebilir.</summary>
    Task<ServiceResult> DeleteAsync(int id, string userId, bool isAdmin);
}
