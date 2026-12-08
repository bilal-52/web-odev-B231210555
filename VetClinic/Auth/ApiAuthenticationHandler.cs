using System.Net.Http.Headers;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetClinic.Models;
using VetClinic.Services.Interfaces;

namespace VetClinic.Auth;

/// <summary>
/// REST API ve MCP uç noktası için "Authorization" başlığı tabanlı kimlik doğrulama:
///   • Basic  base64(email:şifre)      → MCP Inspector'da en kolay yöntem
///   • Bearer vet_xxx (kişisel anahtar) → Hesabım sayfasından üretilir
/// Tarayıcı kullanıcıları ise normal Identity çerezi ile doğrulanır (Program.cs'deki policy scheme).
/// </summary>
public class ApiAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    UserManager<ApplicationUser> userManager,
    IUserClaimsPrincipalFactory<ApplicationUser> claimsFactory,
    IApiTokenService tokenService)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "ApiAuth";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!AuthenticationHeaderValue.TryParse(Request.Headers.Authorization, out var header)
            || string.IsNullOrWhiteSpace(header.Parameter))
            return AuthenticateResult.NoResult();

        ApplicationUser? user;

        if (header.Scheme.Equals("Basic", StringComparison.OrdinalIgnoreCase))
        {
            string decoded;
            try { decoded = Encoding.UTF8.GetString(Convert.FromBase64String(header.Parameter)); }
            catch (FormatException) { return AuthenticateResult.Fail("Basic başlığı geçersiz."); }

            var separator = decoded.IndexOf(':');
            if (separator < 0) return AuthenticateResult.Fail("Basic başlığı 'email:şifre' biçiminde olmalıdır.");

            user = await userManager.FindByEmailAsync(decoded[..separator]);
            if (user is null || await userManager.IsLockedOutAsync(user))
                return AuthenticateResult.Fail("E-posta veya şifre hatalı.");

            if (!await userManager.CheckPasswordAsync(user, decoded[(separator + 1)..]))
            {
                await userManager.AccessFailedAsync(user); // kaba kuvvet denemelerine karşı kilitleme sayacı
                return AuthenticateResult.Fail("E-posta veya şifre hatalı.");
            }
        }
        else if (header.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase))
        {
            user = await tokenService.FindUserByTokenAsync(header.Parameter);
            if (user is null) return AuthenticateResult.Fail("Erişim anahtarı geçersiz.");
        }
        else
        {
            return AuthenticateResult.NoResult();
        }

        // Identity'nin kendi fabrikası: NameIdentifier, Name, Role claim'lerini ekler
        var principal = await claimsFactory.CreateAsync(user);
        return AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Basic realm=\"VetClinic\", Bearer";
        return Task.CompletedTask;
    }
}
