using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models;

public class VaccinationRecord
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly AdministeredDate { get; set; }

    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly NextDueDate { get; set; }

    [StringLength(500)]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }
}
