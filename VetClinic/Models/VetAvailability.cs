using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models;

/// <summary>Hekimin haftalık müsaitlik aralığı (ör. Pazartesi 09:00-17:00).</summary>
public class VetAvailability
{
    public int Id { get; set; }

    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; }

    [Display(Name = "Başlangıç")]
    public TimeOnly StartTime { get; set; }

    [Display(Name = "Bitiş")]
    public TimeOnly EndTime { get; set; }
}
