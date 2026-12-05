using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinic.Common;
using VetClinic.Models;

namespace VetClinic.Data;

/// <summary>
/// Uygulama açılışında migration'ları uygular ve örnek verileri ekler.
/// Tarihler bugüne göre hesaplanır; böylece demo verisi her zaman güncel görünür.
/// </summary>
public static class DbInitializer
{
    public const string DefaultPassword = "sau";

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        await db.Database.MigrateAsync();

        // ---------- 1) Roller ----------
        foreach (var role in new[] { Roles.Admin, Roles.Veteriner, Roles.Uye })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // ---------- 2) Zorunlu Admin hesabı ----------
        await EnsureUserAsync(userManager, "b231210555@sakarya.edu.tr", "Belal Almasri", Roles.Admin);

        // Örnek veriler yalnızca boş veritabanına eklenir
        if (await db.Clinics.AnyAsync()) return;

        // ---------- 3) Klinik ----------
        var clinic = new Clinic
        {
            Name = "Sakarya Pati Veteriner Kliniği",
            Address = "Esentepe Kampüsü Yanı, Üniversite Cd. No:12, Serdivan / Sakarya",
            Phone = "0264 555 12 34",
            Email = "iletisim@patiklinik.com",
            OpeningTime = new TimeOnly(9, 0),
            ClosingTime = new TimeOnly(18, 0)
        };
        db.Clinics.Add(clinic);

        // ---------- 4) Hizmetler ----------
        var muayene = new ServiceItem { Name = "Genel Muayene", Description = "Genel sağlık kontrolü, fiziksel muayene ve danışmanlık.", DurationMinutes = 30, Price = 500m, Clinic = clinic };
        var asi = new ServiceItem { Name = "Aşı Uygulaması", Description = "Karma, kuduz, lösemi vb. koruyucu aşı uygulamaları.", DurationMinutes = 20, Price = 350m, Clinic = clinic };
        var kisir = new ServiceItem { Name = "Kısırlaştırma", Description = "Genel anestezi altında kısırlaştırma operasyonu.", DurationMinutes = 60, Price = 3500m, Clinic = clinic };
        var dis = new ServiceItem { Name = "Diş Temizliği", Description = "Diş taşı temizliği ve ağız içi bakım.", DurationMinutes = 45, Price = 1500m, Clinic = clinic };
        var tiras = new ServiceItem { Name = "Tıraş ve Bakım", Description = "Yıkama, tüy kesimi, tırnak ve kulak bakımı.", DurationMinutes = 60, Price = 800m, Clinic = clinic };
        db.ServiceItems.AddRange(muayene, asi, kisir, dis, tiras);

        // ---------- 5) Veterinerler (+ giriş hesapları) ----------
        var vet1User = await EnsureUserAsync(userManager, "vet1@sakarya.edu.tr", "Dr. Ayşe Yılmaz", Roles.Veteriner);
        var vet2User = await EnsureUserAsync(userManager, "vet2@sakarya.edu.tr", "Dr. Mehmet Kaya", Roles.Veteriner);
        var vet3User = await EnsureUserAsync(userManager, "vet3@sakarya.edu.tr", "Dr. Zeynep Demir", Roles.Veteriner);

        var vet1 = new Veterinarian
        {
            UserId = vet1User.Id, FullName = "Dr. Ayşe Yılmaz", Specialty = "Küçük Hayvan",
            Bio = "Kedi ve köpek iç hastalıkları alanında 10 yıllık deneyim.", Clinic = clinic,
            Services = { muayene, asi, dis },
            Availabilities = WeekDays(DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday)
                .Select(d => new VetAvailability { DayOfWeek = d, StartTime = new(9, 0), EndTime = new(17, 0) }).ToList()
        };
        var vet2 = new Veterinarian
        {
            UserId = vet2User.Id, FullName = "Dr. Mehmet Kaya", Specialty = "Cerrahi",
            Bio = "Yumuşak doku cerrahisi ve ortopedi uzmanı.", Clinic = clinic,
            Services = { muayene, kisir },
            Availabilities = WeekDays(DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday)
                .Select(d => new VetAvailability { DayOfWeek = d, StartTime = new(10, 0), EndTime = new(18, 0) }).ToList()
        };
        var vet3 = new Veterinarian
        {
            UserId = vet3User.Id, FullName = "Dr. Zeynep Demir", Specialty = "Dermatoloji",
            Bio = "Deri ve tüy hastalıkları, alerji ve egzotik hayvan bakımı.", Clinic = clinic,
            Services = { muayene, asi, tiras },
            Availabilities =
            [
                new() { DayOfWeek = DayOfWeek.Tuesday, StartTime = new(9, 0), EndTime = new(16, 0) },
                new() { DayOfWeek = DayOfWeek.Thursday, StartTime = new(9, 0), EndTime = new(16, 0) },
                new() { DayOfWeek = DayOfWeek.Saturday, StartTime = new(9, 0), EndTime = new(13, 0) }
            ]
        };
        db.Veterinarians.AddRange(vet1, vet2, vet3);

        // ---------- 6) Üyeler ve evcil hayvanlar ----------
        var uye1 = await EnsureUserAsync(userManager, "uye1@sakarya.edu.tr", "Ahmet Öztürk", Roles.Uye, "0532 111 22 33");
        var uye2 = await EnsureUserAsync(userManager, "uye2@sakarya.edu.tr", "Elif Şahin", Roles.Uye, "0533 444 55 66");

        var today = DateOnly.FromDateTime(DateTime.Today);

        var pamuk = new Pet { Name = "Pamuk", Species = "Kedi", Breed = "Van Kedisi", BirthDate = today.AddYears(-3).AddMonths(-2), WeightKg = 4.2, OwnerId = uye1.Id };
        var karabas = new Pet { Name = "Karabaş", Species = "Köpek", Breed = "Kangal", BirthDate = today.AddYears(-5).AddMonths(-7), WeightKg = 48.5, OwnerId = uye1.Id };
        var mavis = new Pet { Name = "Maviş", Species = "Kuş", Breed = "Muhabbet Kuşu", BirthDate = today.AddYears(-1).AddMonths(-4), WeightKg = 0.04, OwnerId = uye2.Id };
        db.Pets.AddRange(pamuk, karabas, mavis);

        // ---------- 7) Aşı kayıtları (geçmiş + yaklaşan) ----------
        db.VaccinationRecords.AddRange(
            new VaccinationRecord { Pet = pamuk, VaccineName = "Karma Aşı (FVRCP)", AdministeredDate = today.AddMonths(-11), NextDueDate = today.AddDays(30), Notes = "Yıllık rapel dozu." },
            new VaccinationRecord { Pet = pamuk, VaccineName = "Kuduz Aşısı", AdministeredDate = today.AddMonths(-12).AddDays(14), NextDueDate = today.AddDays(14), Notes = "Yasal zorunlu aşı." },
            new VaccinationRecord { Pet = pamuk, VaccineName = "İç-Dış Parazit", AdministeredDate = today.AddMonths(-4), NextDueDate = today.AddMonths(-1), Notes = "Dozu geçmiş, yenilenmeli." },
            new VaccinationRecord { Pet = karabas, VaccineName = "Karma Aşı (DHPPi+L)", AdministeredDate = today.AddMonths(-6), NextDueDate = today.AddMonths(6) },
            new VaccinationRecord { Pet = karabas, VaccineName = "Kuduz Aşısı", AdministeredDate = today.AddMonths(-2), NextDueDate = today.AddMonths(10) },
            new VaccinationRecord { Pet = mavis, VaccineName = "Polyomavirüs Aşısı", AdministeredDate = today.AddMonths(-3), NextDueDate = today.AddMonths(9) });

        // ---------- 8) Örnek randevular (hekimlerin çalışma günlerine denk gelecek şekilde) ----------
        var vet1Days = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
        var vet2Days = new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday };
        var vet3Days = new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Saturday };

        db.Appointments.AddRange(
            // Geçmiş, tamamlanmış (muayene notu girilmiş)
            NewAppointment(pamuk, vet1, muayene, PreviousDay(today.AddDays(-14), vet1Days), new(10, 0), AppointmentStatus.Tamamlandi,
                "Genel durum iyi. Hafif diş taşı mevcut, 6 ay içinde diş temizliği önerildi."),
            // Geçmiş, onaylanmış ama henüz tamamlanmamış (hekim panelinde 'Tamamla' demosu için)
            NewAppointment(karabas, vet1, asi, PreviousDay(today.AddDays(-1), vet1Days), new(14, 0), AppointmentStatus.Onaylandi),
            // Gelecek, onay bekliyor
            NewAppointment(pamuk, vet1, asi, NextDay(today.AddDays(1), vet1Days), new(10, 0), AppointmentStatus.Bekliyor),
            // Gelecek, onaylanmış
            NewAppointment(karabas, vet2, kisir, NextDay(today.AddDays(2), vet2Days), new(11, 0), AppointmentStatus.Onaylandi),
            // Gelecek, onay bekliyor (2. üye)
            NewAppointment(mavis, vet3, muayene, NextDay(today.AddDays(1), vet3Days), new(9, 30), AppointmentStatus.Bekliyor),
            // Reddedilmiş örnek
            NewAppointment(mavis, vet3, tiras, PreviousDay(today.AddDays(-7), vet3Days), new(10, 0), AppointmentStatus.Reddedildi));

        await db.SaveChangesAsync();
    }

    // ------------------------------------------------------------------

    private static async Task<ApplicationUser> EnsureUserAsync(UserManager<ApplicationUser> userManager,
        string email, string fullName, string role, string? phone = null)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email, Email = email, FullName = fullName,
                PhoneNumber = phone, EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(user, DefaultPassword);
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    $"{email} oluşturulamadı: {string.Join(", ", result.Errors.Select(e => e.Description))}");
        }

        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);

        return user;
    }

    private static Appointment NewAppointment(Pet pet, Veterinarian vet, ServiceItem service, DateOnly date,
        TimeOnly start, AppointmentStatus status, string? note = null) => new()
    {
        Pet = pet,
        Veterinarian = vet,
        ServiceItem = service,
        AppointmentDate = date,
        StartTime = start,
        EndTime = start.AddMinutes(service.DurationMinutes),
        TotalPrice = service.Price,
        Status = status,
        ExaminationNote = note,
        CreatedAt = DateTime.Now.AddDays(-20)
    };

    private static DayOfWeek[] WeekDays(params DayOfWeek[] days) => days;

    /// <summary>from tarihinden itibaren ileriye doğru, verilen günlerden ilkine denk gelen tarih.</summary>
    private static DateOnly NextDay(DateOnly from, DayOfWeek[] days)
    {
        while (!days.Contains(from.DayOfWeek)) from = from.AddDays(1);
        return from;
    }

    /// <summary>from tarihinden itibaren geriye doğru, verilen günlerden ilkine denk gelen tarih.</summary>
    private static DateOnly PreviousDay(DateOnly from, DayOfWeek[] days)
    {
        while (!days.Contains(from.DayOfWeek)) from = from.AddDays(-1);
        return from;
    }
}
