# CLAUDE.md — VetClinic Project Guide

## Overview
**Veteriner Kliniği Randevu ve Hasta Takip Sistemi** built with **ASP.NET Core MVC (.NET 10 LTS)**, **EF Core + SQLite**, **ASP.NET Core Identity**, **Bootstrap 5**, and **ModelContextProtocol.AspNetCore**.
UI and validation messages are in **Turkish**.

## Commands
- Build: `dotnet build VetClinic`
- Run app: `dotnet run --project VetClinic --launch-profile http` (runs on `http://localhost:5062`, HTTPS on `https://localhost:7075`)
- Add migration: `dotnet tool run dotnet-ef migrations add <Name> --project VetClinic --output-dir Data/Migrations`
- Update database manually: `dotnet tool run dotnet-ef database update --project VetClinic` (also runs automatically on startup via `DbInitializer.SeedAsync`)

## Architecture & Key Rules
1. **Single Shared Service Layer (`VetClinic/Services/`)**
   - `IClinicService` / `ClinicService`
   - `IVetService` / `VetService`
   - `IPetService` / `PetService`
   - `IVaccinationService` / `VaccinationService`
   - `IAppointmentService` / `AppointmentService`
   - `IReportService` / `ReportService`
   - `IApiTokenService` / `ApiTokenService`
   - **Rule:** MVC Controllers (`Controllers/`), REST API Controllers (`Controllers/Api/`), and MCP Tools (`Mcp/VetClinicTools.cs`) MUST call these shared services. Never inject `ApplicationDbContext` into Controllers or MCP Tools.

2. **Authentication, Roles & IDOR Security**
   - Roles (`VetClinic/Common/Roles.cs`): `Admin`, `Veteriner`, `Üye`.
   - Default seeded password for all demo accounts is `sau`:
     - Admin: `b231210555@sakarya.edu.tr`
     - Vets: `vet1@sakarya.edu.tr`, `vet2@sakarya.edu.tr`, `vet3@sakarya.edu.tr`
     - Members: `uye1@sakarya.edu.tr`, `uye2@sakarya.edu.tr`
   - Auth Scheme `"VetAuth"` (`Program.cs` + `Auth/ApiAuthenticationHandler.cs`) routes requests with an `Authorization` header (`Basic` or `Bearer`) to `ApiAuth` and browser requests to Identity Cookies.
   - **IDOR Prevention:** Always enforce `IPetService.CanAccessAsync` / `IAppointmentService.CanAccess` (and `OwnerId == currentUserId` for edits) before reading or modifying pets, vaccinations, or appointments.

3. **Appointment Conflict Detection (`AppointmentService.CheckRules`)**
   - Verifies vet offers the chosen service (`VeterinarianServices`).
   - Calculates `EndTime = StartTime.AddMinutes(service.DurationMinutes)`.
   - Verifies `[StartTime, EndTime]` is inside `Clinic` hours and `VetAvailability` for that `DayOfWeek`.
   - Prevents overlaps (`start < existing.EndTime && end > existing.StartTime`) with non-`Reddedildi` appointments.
   - New appointments always start with `AppointmentStatus.Bekliyor`.

4. **MCP Server (`Mcp/VetClinicTools.cs`)**
   - Mapped at `/mcp` with `.RequireAuthorization()` in stateless HTTP transport mode (`options.Stateless = true`).
   - Tools: `uygun_saatler`, `asi_takvimi`, `randevu_olustur`.
   - Always resolves the caller via `IHttpContextAccessor.HttpContext.User` so `asi_takvimi` and `randevu_olustur` are scoped strictly to the authenticated user's pets.

5. **SQLite & Culture Conventions**
   - `ApplicationDbContext.ConfigureConventions` converts `decimal` to `double` for SQLite compatibility (`SUM`/`ORDER BY`).
   - `Program.cs` sets `InvariantCulture` for request binding (`4.2` kg, `yyyy-MM-dd`, `HH:mm`) while display helpers in `Common/Extensions.cs` format in `tr-TR`.
