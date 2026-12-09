using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Common;
using VetClinic.Services.Interfaces;

namespace VetClinic.Controllers;

[Authorize(Roles = Roles.Admin)]
public class AdminController(IReportService reportService) : Controller
{
    public async Task<IActionResult> Index() => View(await reportService.GetDashboardAsync());
}
