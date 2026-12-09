using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Common;
using VetClinic.Models;
using VetClinic.Services.Interfaces;
using VetClinic.ViewModels;

namespace VetClinic.Controllers;

[Authorize]
public class PetsController(
    IPetService petService,
    IVaccinationService vaccinationService,
    IAppointmentService appointmentService) : Controller
{
    private string UserId => User.GetUserId()!;
    private bool IsAdmin => User.IsInRole(Roles.Admin);

    // Üye: kendi hayvanları | Veteriner: randevusu olan hayvanlar | Admin: tümü
    public async Task<IActionResult> Index()
    {
        List<Pet> pets;
        if (IsAdmin) pets = await petService.GetAllAsync();
        else if (User.IsInRole(Roles.Veteriner)) pets = await petService.GetByVetUserAsync(UserId);
        else pets = await petService.GetByOwnerAsync(UserId);

        return View(pets);
    }

    public async Task<IActionResult> Details(int id)
    {
        var pet = await petService.GetByIdAsync(id);
        if (pet is null) return NotFound();

        // IDOR koruması: URL'deki id değiştirilse bile başkasının hayvanı görüntülenemez
        if (!await petService.CanAccessAsync(id, UserId, IsAdmin)) return Forbid();

        var appointments = (await appointmentService.GetByPetAsync(id))
            .Where(a => appointmentService.CanAccess(a, UserId, IsAdmin))
            .ToList();

        return View(new PetDetailsViewModel
        {
            Pet = pet,
            Schedule = (await vaccinationService.GetScheduleAsync(id))!,
            Appointments = appointments,
            CanEditPet = pet.OwnerId == UserId
        });
    }

    [Authorize(Roles = Roles.Uye)]
    public IActionResult Create() => View(new PetFormViewModel());

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Uye)]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var pet = new Pet
        {
            Name = model.Name.Trim(),
            Species = model.Species,
            Breed = model.Breed,
            BirthDate = model.BirthDate!.Value,
            WeightKg = model.WeightKg!.Value,
            OwnerId = UserId // sahiplik formdan değil, oturumdan alınır
        };

        var result = await petService.CreateAsync(pet, model.Photo);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(model);
        }
        TempData["Success"] = $"{pet.Name} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Uye)]
    public async Task<IActionResult> Edit(int id)
    {
        var pet = await petService.GetByIdAsync(id);
        if (pet is null) return NotFound();
        if (pet.OwnerId != UserId) return Forbid();

        return View(new PetFormViewModel
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg,
            ExistingPhotoUrl = pet.PhotoUrl
        });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Uye)]
    public async Task<IActionResult> Edit(int id, PetFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        var existing = await petService.GetByIdAsync(id);
        if (existing is null) return NotFound();
        if (existing.OwnerId != UserId) return Forbid();

        if (!ModelState.IsValid)
        {
            model.ExistingPhotoUrl = existing.PhotoUrl;
            return View(model);
        }

        var result = await petService.UpdateAsync(new Pet
        {
            Id = id,
            Name = model.Name.Trim(),
            Species = model.Species,
            Breed = model.Breed,
            BirthDate = model.BirthDate!.Value,
            WeightKg = model.WeightKg!.Value
        }, model.Photo, UserId);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            model.ExistingPhotoUrl = existing.PhotoUrl;
            return View(model);
        }
        TempData["Success"] = "Bilgiler güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = Roles.Uye + "," + Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var pet = await petService.GetByIdAsync(id);
        if (pet is null) return NotFound();
        if (!IsAdmin && pet.OwnerId != UserId) return Forbid();
        return View(pet);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = Roles.Uye + "," + Roles.Admin)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await petService.DeleteAsync(id, UserId, IsAdmin);
        if (!result.Succeeded) return NotFound();

        TempData["Success"] = "Evcil hayvan kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }
}
