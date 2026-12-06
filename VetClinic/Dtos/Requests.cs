using System.ComponentModel.DataAnnotations;

namespace VetClinic.Dtos;

/// <summary>POST /api/appointments ve POST /api/pets/{id}/vaccinations istek gövdeleri.</summary>
public class CreateAppointmentRequest
{
    [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
    public int? PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçiniz.")]
    public int? ServiceItemId { get; set; }

    [Required(ErrorMessage = "Veteriner seçiniz.")]
    public int? VeterinarianId { get; set; }

    [Required(ErrorMessage = "Tarih zorunludur.")]
    public DateOnly? AppointmentDate { get; set; }

    [Required(ErrorMessage = "Saat zorunludur.")]
    public TimeOnly? StartTime { get; set; }
}

public class CreateVaccinationRequest
{
    [Required(ErrorMessage = "Aşı adı zorunludur."), StringLength(100)]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
    public DateOnly? AdministeredDate { get; set; }

    [Required(ErrorMessage = "Sonraki doz tarihi zorunludur.")]
    public DateOnly? NextDueDate { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}
