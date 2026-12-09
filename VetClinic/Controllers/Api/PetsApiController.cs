using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Common;
using VetClinic.Dtos;
using VetClinic.Models;
using VetClinic.Services.Interfaces;

namespace VetClinic.Controllers.Api;

[ApiController]
[Route("api/pets")]
[Authorize] // Çerez veya Authorization: Basic/Bearer
public class PetsApiController(IPetService petService, IVaccinationService vaccinationService) : ControllerBase
{
    private string UserId => User.GetUserId()!;
    private bool IsAdmin => User.IsInRole(Roles.Admin);

    /// <summary>GET /api/pets — giriş yapan kullanıcının kendi hayvanları.</summary>
    [HttpGet]
    public async Task<ActionResult<List<PetDto>>> GetMine()
    {
        var pets = await petService.GetByOwnerAsync(UserId);
        return Ok(pets.Select(p => new PetDto(p.Id, p.Name, p.Species, p.Breed, p.BirthDate.ToString("yyyy-MM-dd"), p.WeightKg)));
    }

    /// <summary>GET /api/pets/{petId}/vaccinations — geçmiş ve yaklaşan aşılar.</summary>
    [HttpGet("{petId:int}/vaccinations")]
    [ProducesResponseType<PetVaccinationsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PetVaccinationsDto>> GetVaccinations(int petId)
    {
        var pet = await petService.GetByIdAsync(petId);
        if (pet is null) return NotFound(new { message = "Evcil hayvan bulunamadı." });

        // IDOR: başka bir üyenin hayvanı → 403
        if (!await petService.CanAccessAsync(petId, UserId, IsAdmin)) return Forbid();

        return Ok(await vaccinationService.GetScheduleAsync(petId));
    }

    /// <summary>POST /api/pets/{petId}/vaccinations — yeni aşı kaydı (201 Created).</summary>
    [HttpPost("{petId:int}/vaccinations")]
    [ProducesResponseType<VaccinationDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VaccinationDto>> AddVaccination(int petId, CreateVaccinationRequest request)
    {
        if (await petService.GetByIdAsync(petId) is null) return NotFound(new { message = "Evcil hayvan bulunamadı." });
        if (!await petService.CanAccessAsync(petId, UserId, IsAdmin)) return Forbid();

        var result = await vaccinationService.CreateAsync(new VaccinationRecord
        {
            PetId = petId,
            VaccineName = request.VaccineName,
            AdministeredDate = request.AdministeredDate!.Value,
            NextDueDate = request.NextDueDate!.Value,
            Notes = request.Notes
        });
        if (!result.Succeeded) return BadRequest(new { message = result.Error });

        var r = result.Value!;
        var dto = new VaccinationDto(r.Id, r.VaccineName, r.AdministeredDate.ToString("yyyy-MM-dd"),
            r.NextDueDate.ToString("yyyy-MM-dd"),
            r.NextDueDate.DayNumber - DateOnly.FromDateTime(DateTime.Today).DayNumber, r.Notes);

        return CreatedAtAction(nameof(GetVaccinations), new { petId }, dto);
    }
}
