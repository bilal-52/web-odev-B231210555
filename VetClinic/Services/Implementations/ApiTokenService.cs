using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Services.Interfaces;

namespace VetClinic.Services.Implementations;

public class ApiTokenService(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : IApiTokenService
{
    private const string Provider = "VetClinicApi";
    private const string TokenName = "AccessToken";

    public async Task<string> GenerateAsync(string userId)
    {
        var user = await userManager.FindByIdAsync(userId)
                   ?? throw new InvalidOperationException("Kullanıcı bulunamadı.");

        // 32 bayt kriptografik rastgele değer → okunabilir anahtar
        var token = "vet_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        await userManager.SetAuthenticationTokenAsync(user, Provider, TokenName, Hash(token));
        return token;
    }

    public Task<bool> HasTokenAsync(string userId) =>
        db.UserTokens.AnyAsync(t => t.UserId == userId && t.LoginProvider == Provider && t.Name == TokenName);

    public async Task RevokeAsync(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is not null)
            await userManager.RemoveAuthenticationTokenAsync(user, Provider, TokenName);
    }

    public async Task<ApplicationUser?> FindUserByTokenAsync(string token)
    {
        var hash = Hash(token);
        var userId = await db.UserTokens
            .Where(t => t.LoginProvider == Provider && t.Name == TokenName && t.Value == hash)
            .Select(t => t.UserId)
            .FirstOrDefaultAsync();

        return userId is null ? null : await userManager.FindByIdAsync(userId);
    }

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
