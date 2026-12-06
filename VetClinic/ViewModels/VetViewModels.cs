using System.ComponentModel.DataAnnotations;
using VetClinic.Models;

namespace VetClinic.ViewModels;

/// <summary>Admin panelinde hekim ekleme/düzenleme formu.</summary>
public class VetFormViewModel
{
    public int? Id { get; set; }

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

    [Required(ErrorMessage = "Klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int? ClinicId { get; set; }

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "Giriş E-postası")]
    public string Email { get; set; } = string.Empty;

    // Yalnızca yeni hekim oluştururken zorunlu (controller'da kontrol edilir)
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string? Password { get; set; }

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SelectedServiceIds { get; set; } = new();

    // Form için seçenek listeleri
    public List<ServiceItem> AllServices { get; set; } = new();
    public List<Clinic> AllClinics { get; set; } = new();
}

/// <summary>Hekim müsaitlik saatleri sayfası.</summary>
public class AvailabilityViewModel
{
    public Veterinarian Veterinarian { get; set; } = null!;

    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç")]
    public TimeOnly? StartTime { get; set; } = new(9, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş")]
    public TimeOnly? EndTime { get; set; } = new(17, 0);
}
