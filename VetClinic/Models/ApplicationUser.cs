using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetClinic.Models;

/// <summary>
/// Sisteme giriş yapan tüm kullanıcılar (Admin, Veteriner, Üye).
/// IdentityUser zaten Email, PhoneNumber, PasswordHash gibi alanları içerir.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [Required, StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    // Üye rolündeki kullanıcının evcil hayvanları
    public ICollection<Pet> Pets { get; set; } = new List<Pet>();

    // Veteriner rolündeki kullanıcının hekim profili (opsiyonel, 1-1)
    public Veterinarian? VeterinarianProfile { get; set; }
}
