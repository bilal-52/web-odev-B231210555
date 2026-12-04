using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models;

public class Veterinarian
{
    public int Id { get; set; }

    // Veteriner rolündeki Identity kullanıcısı ile 1-1 ilişki
    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Uzmanlık Alanı")]
    public string Specialty { get; set; } = string.Empty;

    [StringLength(1000)]
    [Display(Name = "Biyografi")]
    public string? Bio { get; set; }

    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    // Çoka-çok: hekimin verebildiği hizmetler (ara tablo: VeterinarianServices)
    public ICollection<ServiceItem> Services { get; set; } = new List<ServiceItem>();

    public ICollection<VetAvailability> Availabilities { get; set; } = new List<VetAvailability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
