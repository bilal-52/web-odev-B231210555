using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Common;
using VetClinic.Models;
using VetClinic.Services.Interfaces;
using VetClinic.ViewModels;

namespace VetClinic.Controllers;

/// <summary>Veteriner hekim yönetimi (hizmet ataması ve müsaitlik saatleri dahil) — yalnızca Admin.</summary>
[Authorize(Roles = Roles.Admin)]
public class VeterinariansController(IVetService vetService, IClinicService clinicService) : Controller
{
    public async Task<IActionResult> Index() => View(await vetService.GetAllAsync());

    public async Task<IActionResult> Details(int id)
    {
        var vet = await vetService.GetByIdAsync(id);
        return vet is null ? NotFound() : View(vet);
    }

    public async Task<IActionResult> Create()
    {
        var model = new VetFormViewModel();
        await FillListsAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VetFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
            ModelState.AddModelError(nameof(model.Password), "Yeni hekim için şifre zorunludur.");

        if (ModelState.IsValid)
        {
            var result = await vetService.CreateAsync(model);
            if (result.Succeeded)
            {
                TempData["Success"] = $"{model.FullName} eklendi. Şimdi müsaitlik saatlerini tanımlayın.";
                return RedirectToAction(nameof(Availability), new { id = result.Value!.Id });
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }
        await FillListsAsync(model);
        return View(model);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var vet = await vetService.GetByIdAsync(id);
        if (vet is null) return NotFound();

        var model = new VetFormViewModel
        {
            Id = vet.Id,
            FullName = vet.FullName,
            Specialty = vet.Specialty,
            Bio = vet.Bio,
            ClinicId = vet.ClinicId,
            Email = vet.User?.Email ?? string.Empty,
            SelectedServiceIds = vet.Services.Select(s => s.Id).ToList()
        };
        await FillListsAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VetFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        if (ModelState.IsValid)
        {
            var result = await vetService.UpdateAsync(model);
            if (result.Succeeded)
            {
                TempData["Success"] = "Hekim bilgileri güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }
        await FillListsAsync(model);
        return View(model);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var vet = await vetService.GetByIdAsync(id);
        return vet is null ? NotFound() : View(vet);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await vetService.DeleteAsync(id);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? "Hekim silindi." : result.Error;
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Müsaitlik saatleri ----------------

    public async Task<IActionResult> Availability(int id)
    {
        var vet = await vetService.GetByIdAsync(id);
        return vet is null ? NotFound() : View(new AvailabilityViewModel { Veterinarian = vet });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability(int id, AvailabilityViewModel model)
    {
        var vet = await vetService.GetByIdAsync(id);
        if (vet is null) return NotFound();

        ModelState.Remove(nameof(AvailabilityViewModel.Veterinarian));
        if (ModelState.IsValid)
        {
            var result = await vetService.AddAvailabilityAsync(new VetAvailability
            {
                VeterinarianId = id,
                DayOfWeek = model.DayOfWeek,
                StartTime = model.StartTime!.Value,
                EndTime = model.EndTime!.Value
            });
            if (result.Succeeded)
            {
                TempData["Success"] = "Müsaitlik eklendi.";
                return RedirectToAction(nameof(Availability), new { id });
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }
        model.Veterinarian = vet;
        return View(nameof(Availability), model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveAvailability(int id, int availabilityId)
    {
        var result = await vetService.RemoveAvailabilityAsync(availabilityId);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? "Müsaitlik silindi." : result.Error;
        return RedirectToAction(nameof(Availability), new { id });
    }

    private async Task FillListsAsync(VetFormViewModel model)
    {
        model.AllServices = await clinicService.GetAllServicesAsync();
        model.AllClinics = await clinicService.GetAllClinicsAsync();
    }
}
