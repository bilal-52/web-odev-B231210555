using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Common;
using VetClinic.Models;
using VetClinic.Services.Interfaces;

namespace VetClinic.Controllers;

/// <summary>Klinik hizmetleri (Muayene, Aşı, ...) yönetimi — yalnızca Admin.</summary>
[Authorize(Roles = Roles.Admin)]
public class ServiceItemsController(IClinicService clinicService) : Controller
{
    public async Task<IActionResult> Index() => View(await clinicService.GetAllServicesAsync());

    public async Task<IActionResult> Details(int id)
    {
        var service = await clinicService.GetServiceByIdAsync(id);
        return service is null ? NotFound() : View(service);
    }

    public async Task<IActionResult> Create()
    {
        await LoadClinicsAsync();
        return View(new ServiceItem { DurationMinutes = 30 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Description,DurationMinutes,Price,ClinicId")] ServiceItem service)
    {
        if (ModelState.IsValid)
        {
            var result = await clinicService.CreateServiceAsync(service);
            if (result.Succeeded)
            {
                TempData["Success"] = "Hizmet eklendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }
        await LoadClinicsAsync(service.ClinicId);
        return View(service);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var service = await clinicService.GetServiceByIdAsync(id);
        if (service is null) return NotFound();
        await LoadClinicsAsync(service.ClinicId);
        return View(service);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description,DurationMinutes,Price,ClinicId")] ServiceItem service)
    {
        if (id != service.Id) return BadRequest();

        if (ModelState.IsValid)
        {
            var result = await clinicService.UpdateServiceAsync(service);
            if (result.Succeeded)
            {
                TempData["Success"] = "Hizmet güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }
        await LoadClinicsAsync(service.ClinicId);
        return View(service);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var service = await clinicService.GetServiceByIdAsync(id);
        return service is null ? NotFound() : View(service);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await clinicService.DeleteServiceAsync(id);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? "Hizmet silindi." : result.Error;
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadClinicsAsync(int? selectedId = null) =>
        ViewBag.Clinics = new SelectList(await clinicService.GetAllClinicsAsync(), "Id", "Name", selectedId);
}
