using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Common;
using VetClinic.Models;
using VetClinic.Services.Interfaces;

namespace VetClinic.Controllers;

/// <summary>
/// Aşı kayıtları CRUD. Kural: hayvana erişebilen (sahibi, randevusu olan hekim veya Admin)
/// kullanıcı aşı kaydı ekleyebilir/düzenleyebilir. Liste, hayvan detay sayfasında gösterilir.
/// </summary>
[Authorize]
public class VaccinationsController(IVaccinationService vaccinationService, IPetService petService) : Controller
{
    private string UserId => User.GetUserId()!;
    private bool IsAdmin => User.IsInRole(Roles.Admin);

    public async Task<IActionResult> Create(int petId)
    {
        var pet = await petService.GetByIdAsync(petId);
        if (pet is null) return NotFound();
        if (!await petService.CanAccessAsync(petId, UserId, IsAdmin)) return Forbid();

        ViewBag.PetName = pet.Name;
        var today = DateOnly.FromDateTime(DateTime.Today);
        return View(new VaccinationRecord { PetId = petId, AdministeredDate = today, NextDueDate = today.AddYears(1) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("PetId,VaccineName,AdministeredDate,NextDueDate,Notes")] VaccinationRecord record)
    {
        var pet = await petService.GetByIdAsync(record.PetId);
        if (pet is null) return NotFound();
        if (!await petService.CanAccessAsync(record.PetId, UserId, IsAdmin)) return Forbid();

        if (ModelState.IsValid)
        {
            var result = await vaccinationService.CreateAsync(record);
            if (result.Succeeded)
            {
                TempData["Success"] = "Aşı kaydı eklendi.";
                return RedirectToAction("Details", "Pets", new { id = record.PetId });
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }
        ViewBag.PetName = pet.Name;
        return View(record);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var record = await vaccinationService.GetByIdAsync(id);
        if (record is null) return NotFound();
        if (!await petService.CanAccessAsync(record.PetId, UserId, IsAdmin)) return Forbid();

        ViewBag.PetName = record.Pet!.Name;
        return View(record);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,VaccineName,AdministeredDate,NextDueDate,Notes")] VaccinationRecord record)
    {
        if (id != record.Id) return BadRequest();

        // PetId formdan değil veritabanındaki kayıttan alınır (başka hayvana taşıma engellenir)
        var existing = await vaccinationService.GetByIdAsync(id);
        if (existing is null) return NotFound();
        if (!await petService.CanAccessAsync(existing.PetId, UserId, IsAdmin)) return Forbid();
        record.PetId = existing.PetId;

        if (ModelState.IsValid)
        {
            var result = await vaccinationService.UpdateAsync(record);
            if (result.Succeeded)
            {
                TempData["Success"] = "Aşı kaydı güncellendi.";
                return RedirectToAction("Details", "Pets", new { id = existing.PetId });
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }
        ViewBag.PetName = existing.Pet!.Name;
        return View(record);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var record = await vaccinationService.GetByIdAsync(id);
        if (record is null) return NotFound();
        if (!await petService.CanAccessAsync(record.PetId, UserId, IsAdmin)) return Forbid();
        return View(record);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var record = await vaccinationService.GetByIdAsync(id);
        if (record is null) return NotFound();
        if (!await petService.CanAccessAsync(record.PetId, UserId, IsAdmin)) return Forbid();

        await vaccinationService.DeleteAsync(id);
        TempData["Success"] = "Aşı kaydı silindi.";
        return RedirectToAction("Details", "Pets", new { id = record.PetId });
    }
}
