using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models;

public class Clinic
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Klinik Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(250)]
    [Display(Name = "Adres")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20)]
    [Display(Name = "Telefon")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(100)]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Açılış Saati")]
    [DataType(DataType.Time)]
    public TimeOnly OpeningTime { get; set; } = new(9, 0);

    [Display(Name = "Kapanış Saati")]
    [DataType(DataType.Time)]
    public TimeOnly ClosingTime { get; set; } = new(18, 0);

    public ICollection<ServiceItem> Services { get; set; } = new List<ServiceItem>();
    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
}
