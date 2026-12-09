using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Common;
using VetClinic.Dtos;
using VetClinic.Services.Interfaces;

namespace VetClinic.Controllers.Api;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = Roles.Admin)]
public class ReportsApiController(IReportService reportService) : ControllerBase
{
    /// <summary>GET /api/reports/services — hizmet türüne göre randevu sayısı ve ciro (LINQ GroupBy).</summary>
    [HttpGet("services")]
    [ProducesResponseType<List<ServiceReportDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<ServiceReportDto>>> GetServiceReport() =>
        Ok(await reportService.GetServiceReportAsync());
}
