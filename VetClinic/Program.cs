using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VetClinic.Auth;
using VetClinic.Common;
using VetClinic.Data;
using VetClinic.Mcp;
using VetClinic.Models;
using VetClinic.Services.Implementations;
using VetClinic.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// ---------------- Veritabanı (EF Core + SQLite) ----------------
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// ---------------- Identity ----------------
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Ödevde zorunlu Admin şifresi "sau" olduğu için karmaşıklık kuralları gevşetildi
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;

        options.User.RequireUniqueEmail = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";

    // API / MCP isteklerinde login sayfasına yönlendirmek yerine 401 / 403 dön
    options.Events.OnRedirectToLogin = ctx => RedirectOrStatus(ctx, StatusCodes.Status401Unauthorized);
    options.Events.OnRedirectToAccessDenied = ctx => RedirectOrStatus(ctx, StatusCodes.Status403Forbidden);
});

// ---------------- Kimlik doğrulama: Çerez + Authorization başlığı ----------------
// "VetAuth" bir yönlendirici (policy) şemadır:
//   İstekte Authorization başlığı varsa → ApiAuth (Basic / Bearer), yoksa → Identity çerezi.
builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = "VetAuth";
        options.DefaultAuthenticateScheme = "VetAuth";
        options.DefaultChallengeScheme = "VetAuth";
        options.DefaultForbidScheme = "VetAuth";
    })
    .AddPolicyScheme("VetAuth", "Çerez veya Authorization başlığı", options =>
    {
        options.ForwardDefaultSelector = ctx =>
            ctx.Request.Headers.ContainsKey("Authorization")
                ? ApiAuthenticationHandler.SchemeName
                : IdentityConstants.ApplicationScheme;
    })
    .AddScheme<AuthenticationSchemeOptions, ApiAuthenticationHandler>(ApiAuthenticationHandler.SchemeName, null);

builder.Services.AddAuthorization();

// ---------------- Ortak servis katmanı (MVC + API + MCP hepsi bunları kullanır) ----------------
builder.Services.AddScoped<IClinicService, ClinicService>();
builder.Services.AddScoped<IVetService, VetService>();
builder.Services.AddScoped<IPetService, PetService>();
builder.Services.AddScoped<IVaccinationService, VaccinationService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IApiTokenService, ApiTokenService>();

// ---------------- MVC + API ----------------
builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();

// ---------------- MCP Sunucusu ----------------
builder.Services.AddMcpServer(options =>
    {
        options.ServerInfo = new() { Name = "VetClinic MCP", Version = "1.0.0" };
    })
    .WithHttpTransport(options => options.Stateless = true) // her istek bağımsız; kullanıcı her istekte doğrulanır
    .WithTools<VetClinicTools>();

var app = builder.Build();

// ---------------- Veritabanını hazırla (migration + seed) ----------------
await DbInitializer.SeedAsync(app.Services);

// ---------------- HTTP pipeline ----------------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Sayı/tarih ayrıştırması için sabit kültür (ör. 12.5 kg her sunucuda aynı okunur).
// Ekranda Türkçe biçimlendirme Common/Extensions.cs içindeki yardımcılarla yapılır.
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(CultureInfo.InvariantCulture),
    SupportedCultures = [CultureInfo.InvariantCulture],
    SupportedUICultures = [CultureInfo.InvariantCulture]
});

app.UseHttpsRedirection();
app.UseStaticFiles(); // çalışma anında yüklenen hayvan fotoğrafları (wwwroot/uploads) için

// Hata kodları için Türkçe sayfa (API ve MCP istekleri hariç; onlar JSON/durum kodu alır)
app.UseWhen(
    ctx => !ctx.Request.Path.StartsWithSegments("/api") && !ctx.Request.Path.StartsWithSegments("/mcp"),
    branch => branch.UseStatusCodePagesWithReExecute("/Home/StatusCode", "?code={0}"));

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// MCP uç noktası: yalnızca giriş yapmış kullanıcılar
app.MapMcp("/mcp").RequireAuthorization();

app.Run();

// API ve MCP isteklerinde yönlendirme yerine durum kodu döndürür
static Task RedirectOrStatus(Microsoft.AspNetCore.Authentication.RedirectContext<Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions> ctx, int statusCode)
{
    if (ctx.Request.Path.StartsWithSegments("/api") || ctx.Request.Path.StartsWithSegments("/mcp"))
    {
        ctx.Response.StatusCode = statusCode;
        return Task.CompletedTask;
    }
    ctx.Response.Redirect(ctx.RedirectUri);
    return Task.CompletedTask;
}
