using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Common;
using VetClinic.Models;
using VetClinic.Services.Interfaces;

namespace VetClinic.Controllers;

[Authorize(Roles = Roles.Admin)]
public class ClinicsController(IClinicService clinicService) : Controller
{
    public async Task<IActionResult> Index() => View(await clinicService.GetAllClinicsAsync());

    public async Task<IActionResult> Details(int id)
    {
        var clinic = await clinicService.GetClinicByIdAsync(id);
        return clinic is null ? NotFound() : View(clinic);
    }

    public IActionResult Create() => View(new Clinic());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Address,Phone,Email,OpeningTime,ClosingTime")] Clinic clinic)
    {
        if (!ModelState.IsValid) return View(clinic);

        var result = await clinicService.CreateClinicAsync(clinic);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(clinic);
        }
        TempData["Success"] = "Klinik eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var clinic = await clinicService.GetClinicByIdAsync(id);
        return clinic is null ? NotFound() : View(clinic);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Address,Phone,Email,OpeningTime,ClosingTime")] Clinic clinic)
    {
        if (id != clinic.Id) return BadRequest();
        if (!ModelState.IsValid) return View(clinic);

        var result = await clinicService.UpdateClinicAsync(clinic);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(clinic);
        }
        TempData["Success"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var clinic = await clinicService.GetClinicByIdAsync(id);
        return clinic is null ? NotFound() : View(clinic);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await clinicService.DeleteClinicAsync(id);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? "Klinik silindi." : result.Error;
        return RedirectToAction(nameof(Index));
    }
}
