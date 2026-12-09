using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Models;
using VetClinic.Services.Interfaces;
using VetClinic.ViewModels;

namespace VetClinic.Controllers;

public class HomeController(IClinicService clinicService, IVetService vetService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var model = new HomeViewModel
        {
            Clinic = await clinicService.GetMainClinicAsync(),
            Services = await clinicService.GetAllServicesAsync(),
            Veterinarians = await vetService.GetAllAsync()
        };
        return View(model);
    }

    [Route("Home/StatusCode")]
    public IActionResult StatusCodePage(int code)
    {
        ViewBag.Code = code;
        return View("StatusCode");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
