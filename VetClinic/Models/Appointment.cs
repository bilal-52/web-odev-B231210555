using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetClinic.Models;

public enum AppointmentStatus
{
    [Display(Name = "Bekliyor")] Bekliyor = 0,
    [Display(Name = "Onaylandı")] Onaylandi = 1,
    [Display(Name = "Reddedildi")] Reddedildi = 2,
    [Display(Name = "Tamamlandı")] Tamamlandi = 3
}

public class Appointment
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    public int ServiceItemId { get; set; }
    public ServiceItem? ServiceItem { get; set; }

    [Display(Name = "Tarih")]
    public DateOnly AppointmentDate { get; set; }

    [Display(Name = "Başlangıç")]
    public TimeOnly StartTime { get; set; }

    // StartTime + ServiceItem.DurationMinutes olarak servis katmanında hesaplanır
    [Display(Name = "Bitiş")]
    public TimeOnly EndTime { get; set; }

    // Randevu anındaki hizmet ücreti (hizmet fiyatı sonradan değişse bile korunur)
    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "Ücret (₺)")]
    public decimal TotalPrice { get; set; }

    [Display(Name = "Durum")]
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Bekliyor;

    [StringLength(2000)]
    [Display(Name = "Muayene Notu")]
    public string? ExaminationNote { get; set; }

    [Display(Name = "Oluşturulma")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
