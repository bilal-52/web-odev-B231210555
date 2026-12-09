using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Dtos;
using VetClinic.Services.Interfaces;

namespace VetClinic.Controllers.Api;

[ApiController]
[Route("api/vets")]
[AllowAnonymous] // hekim listesi ve boş saatler herkese açık bilgi
public class VetsApiController(IVetService vetService, IAppointmentService appointmentService) : ControllerBase
{
    /// <summary>GET /api/vets — tüm hekimler, uzmanlıkları ve verdikleri hizmetler.</summary>
    [HttpGet]
    [ProducesResponseType<List<VetDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<VetDto>>> GetAll() => Ok(await vetService.GetVetDtosAsync());

    /// <summary>GET /api/vets/{id}</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<VetDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VetDto>> GetById(int id)
    {
        var vet = (await vetService.GetVetDtosAsync()).FirstOrDefault(v => v.Id == id);
        return vet is null ? NotFound(new { message = "Hekim bulunamadı." }) : Ok(vet);
    }

    /// <summary>GET /api/vets/available?serviceId=1&amp;date=2026-12-01 — hizmeti veren hekimler ve boş saatleri.</summary>
    [HttpGet("available")]
    [ProducesResponseType<List<AvailableVetSlotsDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<AvailableVetSlotsDto>>> GetAvailable([FromQuery] int? serviceId, [FromQuery] DateOnly? date)
    {
        if (serviceId is null || date is null)
            return BadRequest(new { message = "serviceId ve date (yyyy-MM-dd) parametreleri zorunludur." });

        if (date < DateOnly.FromDateTime(DateTime.Today))
            return BadRequest(new { message = "Geçmiş bir tarih için boş saat sorgulanamaz." });

        var result = await appointmentService.GetAvailableSlotsAsync(serviceId.Value, date.Value);
        if (result.Count == 0)
            return NotFound(new { message = "Hizmet bulunamadı veya bu hizmeti veren hekim yok." });

        return Ok(result);
    }
}
