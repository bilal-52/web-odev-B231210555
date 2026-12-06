namespace VetClinic.Dtos;

// API ve MCP katmanında entity yerine bu DTO'lar döndürülür.
// Böylece navigation property döngüleri ve hassas alanlar (OwnerId, UserId vb.) dışarı sızmaz.

public record ServiceSummaryDto(int Id, string Name, int DurationMinutes, decimal Price);

public record VetDto(
    int Id,
    string FullName,
    string Specialty,
    string? Bio,
    string ClinicName,
    List<ServiceSummaryDto> Services);

public record TimeSlotDto(string StartTime, string EndTime);

public record AvailableVetSlotsDto(
    int VeterinarianId,
    string VeterinarianName,
    string Specialty,
    string ServiceName,
    int DurationMinutes,
    decimal Price,
    string Date,
    List<TimeSlotDto> Slots);

public record VaccinationDto(
    int Id,
    string VaccineName,
    string AdministeredDate,
    string NextDueDate,
    int DaysUntilNextDose,
    string? Notes);

public record PetVaccinationsDto(
    int PetId,
    string PetName,
    string Species,
    List<VaccinationDto> Past,
    List<VaccinationDto> Upcoming);

public record ServiceReportDto(
    int ServiceId,
    string ServiceName,
    int AppointmentCount,
    int CompletedCount,
    decimal TotalRevenue);

public record AppointmentDto(
    int Id,
    string PetName,
    string VeterinarianName,
    string ServiceName,
    string Date,
    string StartTime,
    string EndTime,
    decimal TotalPrice,
    string Status);

public record PetDto(int Id, string Name, string Species, string? Breed, string BirthDate, double WeightKg);
