namespace VetClinic.Services.Interfaces;

/// <summary>
/// MCP Inspector / REST istemcileri için kişisel erişim anahtarı (Bearer token).
/// Anahtarın kendisi saklanmaz; yalnızca SHA-256 özeti AspNetUserTokens tablosunda tutulur.
/// </summary>
public interface IApiTokenService
{
    /// <summary>Yeni anahtar üretir (eskisi geçersiz olur) ve düz metin halini bir kez döndürür.</summary>
    Task<string> GenerateAsync(string userId);
    Task<bool> HasTokenAsync(string userId);
    Task RevokeAsync(string userId);
    Task<Models.ApplicationUser?> FindUserByTokenAsync(string token);
}
