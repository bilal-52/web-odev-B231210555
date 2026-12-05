using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetClinic.Models;

namespace VetClinic.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<ServiceItem> ServiceItems => Set<ServiceItem>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VetAvailability> VetAvailabilities => Set<VetAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<VaccinationRecord> VaccinationRecords => Set<VaccinationRecord>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite decimal tipini yerel olarak desteklemez (SUM / ORDER BY çalışmaz).
        // Bu yüzden decimal alanları veritabanında REAL (double) olarak saklıyoruz.
        configurationBuilder.Properties<decimal>().HaveConversion<double>();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // Identity tabloları için zorunlu

        // ApplicationUser 1 - 0..1 Veterinarian
        builder.Entity<Veterinarian>()
            .HasOne(v => v.User)
            .WithOne(u => u.VeterinarianProfile)
            .HasForeignKey<Veterinarian>(v => v.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Veterinarian>()
            .HasIndex(v => v.UserId)
            .IsUnique();

        // Veterinarian N - N ServiceItem (ara tablo: VeterinarianServices)
        builder.Entity<Veterinarian>()
            .HasMany(v => v.Services)
            .WithMany(s => s.Veterinarians)
            .UsingEntity(j => j.ToTable("VeterinarianServices"));

        builder.Entity<Veterinarian>()
            .HasOne(v => v.Clinic)
            .WithMany(c => c.Veterinarians)
            .HasForeignKey(v => v.ClinicId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ServiceItem>()
            .HasOne(s => s.Clinic)
            .WithMany(c => c.Services)
            .HasForeignKey(s => s.ClinicId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<VetAvailability>()
            .HasOne(a => a.Veterinarian)
            .WithMany(v => v.Availabilities)
            .HasForeignKey(a => a.VeterinarianId)
            .OnDelete(DeleteBehavior.Cascade);

        // Üye silinirse hayvanları da silinir
        builder.Entity<Pet>()
            .HasOne(p => p.Owner)
            .WithMany(u => u.Pets)
            .HasForeignKey(p => p.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<VaccinationRecord>()
            .HasOne(v => v.Pet)
            .WithMany(p => p.Vaccinations)
            .HasForeignKey(v => v.PetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Appointment>(e =>
        {
            e.HasOne(a => a.Pet).WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PetId).OnDelete(DeleteBehavior.Cascade);

            // Randevusu olan hekim / hizmet yanlışlıkla silinemesin
            e.HasOne(a => a.Veterinarian).WithMany(v => v.Appointments)
                .HasForeignKey(a => a.VeterinarianId).OnDelete(DeleteBehavior.Restrict);

            e.HasOne(a => a.ServiceItem).WithMany()
                .HasForeignKey(a => a.ServiceItemId).OnDelete(DeleteBehavior.Restrict);

            // Çakışma sorgusu (hekim + tarih) için indeks
            e.HasIndex(a => new { a.VeterinarianId, a.AppointmentDate });
        });
    }
}
