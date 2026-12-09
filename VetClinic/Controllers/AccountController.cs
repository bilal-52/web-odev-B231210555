using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Common;
using VetClinic.Models;
using VetClinic.Services.Interfaces;
using VetClinic.ViewModels;

namespace VetClinic.Controllers;

public class AccountController(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    IApiTokenService tokenService) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Çok fazla hatalı deneme. Hesabınız 5 dakika kilitlendi.");
            return View(model);
        }
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        // Open-redirect saldırısına karşı yalnızca yerel adreslere yönlendir
        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return LocalRedirect(model.ReturnUrl);

        var user = await userManager.FindByEmailAsync(model.Email);
        return await RedirectByRoleAsync(user!);
    }

    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        return View(new RegisterViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName,
            PhoneNumber = model.PhoneNumber
        };

        var result = await userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, TranslateIdentityError(error));
            return View(model);
        }

        // Kayıt olan herkes otomatik olarak "Üye" (hayvan sahibi) rolünü alır
        await userManager.AddToRoleAsync(user, Roles.Uye);
        await signInManager.SignInAsync(user, isPersistent: false);

        TempData["Success"] = $"Hoş geldiniz {user.FullName}! Şimdi evcil hayvanınızı ekleyebilirsiniz.";
        return RedirectToAction("Index", "Pets");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied() => View();

    // ---------------- Hesabım + MCP / API erişim anahtarı ----------------

    [Authorize, HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        ViewBag.Roles = await userManager.GetRolesAsync(user);
        ViewBag.HasToken = await tokenService.HasTokenAsync(user.Id);
        return View(user);
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateToken()
    {
        var token = await tokenService.GenerateAsync(User.GetUserId()!);
        TempData["NewToken"] = token; // yalnızca bir kez gösterilir
        return RedirectToAction(nameof(Profile));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RevokeToken()
    {
        await tokenService.RevokeAsync(User.GetUserId()!);
        TempData["Success"] = "Erişim anahtarı iptal edildi.";
        return RedirectToAction(nameof(Profile));
    }

    // ------------------------------------------------------------------

    private async Task<IActionResult> RedirectByRoleAsync(ApplicationUser user)
    {
        if (await userManager.IsInRoleAsync(user, Roles.Admin)) return RedirectToAction("Index", "Admin");
        if (await userManager.IsInRoleAsync(user, Roles.Veteriner)) return RedirectToAction("Index", "Appointments");
        return RedirectToAction("Index", "Pets");
    }

    private static string TranslateIdentityError(IdentityError error) => error.Code switch
    {
        "DuplicateUserName" or "DuplicateEmail" => "Bu e-posta adresi zaten kayıtlı.",
        "InvalidEmail" => "E-posta adresi geçersiz.",
        "PasswordTooShort" => "Şifre çok kısa.",
        _ => error.Description
    };
}
