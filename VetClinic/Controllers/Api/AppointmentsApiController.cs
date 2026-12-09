using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Common;
using VetClinic.Dtos;
using VetClinic.Models;
using VetClinic.Services.Interfaces;

namespace VetClinic.Controllers.Api;

[ApiController]
[Route("api/appointments")]
[Authorize]
public class AppointmentsApiController(IAppointmentService appointmentService) : ControllerBase
{
    private string UserId => User.GetUserId()!;
    private bool IsAdmin => User.IsInRole(Roles.Admin);

    /// <summary>GET /api/appointments — kullanıcının rolüne göre randevuları.</summary>
    [HttpGet]
    public async Task<ActionResult<List<AppointmentDto>>> GetMine()
    {
        List<Appointment> list;
        if (IsAdmin) list = await appointmentService.GetAllAsync();
        else if (User.IsInRole(Roles.Veteriner)) list = await appointmentService.GetByVetUserAsync(UserId);
        else list = await appointmentService.GetByOwnerAsync(UserId);

        return Ok(list.Select(ToDto));
    }

    /// <summary>GET /api/appointments/{id}</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppointmentDto>> GetById(int id)
    {
        var appointment = await appointmentService.GetByIdAsync(id);
        if (appointment is null) return NotFound(new { message = "Randevu bulunamadı." });
        if (!appointmentService.CanAccess(appointment, UserId, IsAdmin)) return Forbid();
        return Ok(ToDto(appointment));
    }

    /// <summary>POST /api/appointments — çakışma kontrolü ile randevu oluşturur (201) veya nedeni ile 400 döner.</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Uye)]
    [ProducesResponseType<AppointmentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AppointmentDto>> Create(CreateAppointmentRequest request)
    {
        var result = await appointmentService.CreateAsync(request, UserId);
        if (!result.Succeeded) return BadRequest(new { message = result.Error });

        var created = await appointmentService.GetByIdAsync(result.Value!.Id);
        return CreatedAtAction(nameof(GetById), new { id = created!.Id }, ToDto(created));
    }

    private static AppointmentDto ToDto(Appointment a) => new(
        a.Id, a.Pet!.Name, a.Veterinarian!.FullName, a.ServiceItem!.Name,
        a.AppointmentDate.ToString("yyyy-MM-dd"), a.StartTime.ToHm(), a.EndTime.ToHm(),
        a.TotalPrice, a.Status.ToTr());
}
