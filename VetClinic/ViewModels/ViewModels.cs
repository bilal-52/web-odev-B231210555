using System.ComponentModel.DataAnnotations;
using VetClinic.Dtos;
using VetClinic.Models;

namespace VetClinic.ViewModels;

public class PetFormViewModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür seçiniz.")]
    [StringLength(30)]
    [Display(Name = "Tür")]
    public string Species { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "Irk")]
    public string? Breed { get; set; }

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly? BirthDate { get; set; }

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(0.01, 200, ErrorMessage = "Kilo 0.01 ile 200 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public double? WeightKg { get; set; }

    [Display(Name = "Fotoğraf (isteğe bağlı)")]
    public IFormFile? Photo { get; set; }

    public string? ExistingPhotoUrl { get; set; }

    public static readonly string[] SpeciesOptions =
        ["Kedi", "Köpek", "Kuş", "Tavşan", "Hamster", "Balık", "Sürüngen", "Diğer"];
}

public class PetDetailsViewModel
{
    public Pet Pet { get; set; } = null!;
    public PetVaccinationsDto Schedule { get; set; } = null!;
    public List<Appointment> Appointments { get; set; } = new();
    public bool CanEditPet { get; set; }
}

public class AppointmentFormViewModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int? PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int? ServiceItemId { get; set; }

    [Required(ErrorMessage = "Lütfen bir veteriner ve saat seçiniz.")]
    [Display(Name = "Veteriner")]
    public int? VeterinarianId { get; set; }

    [Required(ErrorMessage = "Tarih zorunludur.")]
    [Display(Name = "Tarih")]
    public DateOnly? AppointmentDate { get; set; }

    [Required(ErrorMessage = "Lütfen bir saat seçiniz.")]
    [Display(Name = "Saat")]
    public TimeOnly? StartTime { get; set; }

    public List<Pet> MyPets { get; set; } = new();
    public List<ServiceItem> Services { get; set; } = new();
}

public class ExaminationNoteViewModel
{
    public int AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }

    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string? ExaminationNote { get; set; }
}

public class DashboardViewModel
{
    public int ClinicCount { get; set; }
    public int ServiceCount { get; set; }
    public int VetCount { get; set; }
    public int PetCount { get; set; }
    public int MemberCount { get; set; }
    public int PendingCount { get; set; }
    public int TodayCount { get; set; }
    public decimal TotalRevenue { get; set; }
    public List<ServiceReportDto> ServiceReport { get; set; } = new();
    public List<Appointment> UpcomingAppointments { get; set; } = new();
}

public class HomeViewModel
{
    public Clinic? Clinic { get; set; }
    public List<ServiceItem> Services { get; set; } = new();
    public List<Veterinarian> Veterinarians { get; set; } = new();
}
