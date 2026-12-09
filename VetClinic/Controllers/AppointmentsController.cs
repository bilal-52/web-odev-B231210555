using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Common;
using VetClinic.Dtos;
using VetClinic.Models;
using VetClinic.Services.Interfaces;
using VetClinic.ViewModels;

namespace VetClinic.Controllers;

/// <summary>
/// Randevular — tek controller, rol bazlı davranış:
///   Üye      → kendi randevuları, yeni randevu, bekleyen randevuyu güncelleme/iptal
///   Veteriner→ kendisine atanmış randevular, onay/red, tamamlama + muayene notu
///   Admin    → tüm randevular ve tüm işlemler
/// </summary>
[Authorize]
public class AppointmentsController(
    IAppointmentService appointmentService,
    IPetService petService,
    IClinicService clinicService) : Controller
{
    private string UserId => User.GetUserId()!;
    private bool IsAdmin => User.IsInRole(Roles.Admin);

    public async Task<IActionResult> Index(AppointmentStatus? status)
    {
        List<Appointment> list;
        if (IsAdmin) list = await appointmentService.GetAllAsync(status);
        else if (User.IsInRole(Roles.Veteriner)) list = await appointmentService.GetByVetUserAsync(UserId, status);
        else list = (await appointmentService.GetByOwnerAsync(UserId))
                    .Where(a => status == null || a.Status == status).ToList();

        ViewBag.Status = status;
        return View(list);
    }

    public async Task<IActionResult> Details(int id)
    {
        var appointment = await appointmentService.GetByIdAsync(id);
        if (appointment is null) return NotFound();

        // IDOR koruması
        if (!appointmentService.CanAccess(appointment, UserId, IsAdmin)) return Forbid();

        return View(appointment);
    }

    // ======================= Üye: oluştur / güncelle / iptal =======================

    [Authorize(Roles = Roles.Uye)]
    public async Task<IActionResult> Create(int? petId, int? serviceId)
    {
        var model = new AppointmentFormViewModel
        {
            PetId = petId,
            ServiceItemId = serviceId,
            AppointmentDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        };
        await FillListsAsync(model);

        if (model.MyPets.Count == 0)
        {
            TempData["Error"] = "Randevu alabilmek için önce bir evcil hayvan eklemelisiniz.";
            return RedirectToAction("Create", "Pets");
        }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Uye)]
    public async Task<IActionResult> Create(AppointmentFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            // İş kuralları (çakışma, mesai, müsaitlik, sahiplik) servis katmanında kontrol edilir
            var result = await appointmentService.CreateAsync(ToRequest(model), UserId);
            if (result.Succeeded)
            {
                TempData["Success"] = "Randevu talebiniz alındı. Hekim onayından sonra kesinleşecektir.";
                return RedirectToAction(nameof(Details), new { id = result.Value!.Id });
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }
        await FillListsAsync(model);
        return View(model);
    }

    [Authorize(Roles = Roles.Uye)]
    public async Task<IActionResult> Edit(int id)
    {
        var appointment = await appointmentService.GetByIdAsync(id);
        if (appointment is null) return NotFound();
        if (appointment.Pet!.OwnerId != UserId) return Forbid();

        if (appointment.Status != AppointmentStatus.Bekliyor)
        {
            TempData["Error"] = "Yalnızca 'Bekliyor' durumundaki randevular güncellenebilir.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var model = new AppointmentFormViewModel
        {
            Id = appointment.Id,
            PetId = appointment.PetId,
            ServiceItemId = appointment.ServiceItemId,
            VeterinarianId = appointment.VeterinarianId,
            AppointmentDate = appointment.AppointmentDate,
            StartTime = appointment.StartTime
        };
        await FillListsAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Uye)]
    public async Task<IActionResult> Edit(int id, AppointmentFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        if (ModelState.IsValid)
        {
            var result = await appointmentService.RescheduleAsync(id, ToRequest(model), UserId);
            if (result.Succeeded)
            {
                TempData["Success"] = "Randevu güncellendi.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }
        await FillListsAsync(model);
        return View(model);
    }

    [Authorize(Roles = Roles.Uye + "," + Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var appointment = await appointmentService.GetByIdAsync(id);
        if (appointment is null) return NotFound();
        if (!IsAdmin && appointment.Pet!.OwnerId != UserId) return Forbid();
        return View(appointment);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = Roles.Uye + "," + Roles.Admin)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await appointmentService.DeleteAsync(id, UserId, IsAdmin);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? "Randevu iptal edildi / silindi." : result.Error;
        return RedirectToAction(nameof(Index));
    }

    // ======================= Veteriner / Admin: onay akışı =======================

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.AdminOrVeteriner)]
    public async Task<IActionResult> Approve(int id)
    {
        var result = await appointmentService.ApproveAsync(id, UserId, IsAdmin);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? "Randevu onaylandı." : result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.AdminOrVeteriner)]
    public async Task<IActionResult> Reject(int id)
    {
        var result = await appointmentService.RejectAsync(id, UserId, IsAdmin);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? "Randevu reddedildi." : result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = Roles.AdminOrVeteriner)]
    public async Task<IActionResult> Complete(int id)
    {
        var appointment = await appointmentService.GetByIdAsync(id);
        if (appointment is null) return NotFound();
        if (!appointmentService.CanAccess(appointment, UserId, IsAdmin)) return Forbid();

        return View(new ExaminationNoteViewModel
        {
            AppointmentId = id,
            Appointment = appointment,
            ExaminationNote = appointment.ExaminationNote
        });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.AdminOrVeteriner)]
    public async Task<IActionResult> Complete(ExaminationNoteViewModel model)
    {
        var appointment = await appointmentService.GetByIdAsync(model.AppointmentId);
        if (appointment is null) return NotFound();
        if (!appointmentService.CanAccess(appointment, UserId, IsAdmin)) return Forbid();

        if (ModelState.IsValid)
        {
            // Zaten tamamlanmışsa yalnızca notu güncelle; değilse tamamla
            var result = appointment.Status == AppointmentStatus.Tamamlandi
                ? await appointmentService.UpdateNoteAsync(model.AppointmentId, model.ExaminationNote, UserId, IsAdmin)
                : await appointmentService.CompleteAsync(model.AppointmentId, model.ExaminationNote, UserId, IsAdmin);

            if (result.Succeeded)
            {
                TempData["Success"] = "Muayene notu kaydedildi.";
                return RedirectToAction(nameof(Details), new { id = model.AppointmentId });
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }
        model.Appointment = appointment;
        return View(model);
    }

    // ------------------------------------------------------------------

    private async Task FillListsAsync(AppointmentFormViewModel model)
    {
        model.MyPets = await petService.GetByOwnerAsync(UserId);
        model.Services = await clinicService.GetAllServicesAsync();
    }

    private static CreateAppointmentRequest ToRequest(AppointmentFormViewModel m) => new()
    {
        PetId = m.PetId,
        ServiceItemId = m.ServiceItemId,
        VeterinarianId = m.VeterinarianId,
        AppointmentDate = m.AppointmentDate,
        StartTime = m.StartTime
    };
}
