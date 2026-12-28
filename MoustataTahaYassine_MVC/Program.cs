using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Models;
using MoustataTahaYassine_MVC.Services;
using MoustataTahaYassine_MVC.Services.Chatbot;

var builder = WebApplication.CreateBuilder(args);

// ---------- MVC ----------
builder.Services.AddControllersWithViews();

// ---------- Base de données ----------
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ---------- Authentification par cookie ----------
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;   // la durée repart quand l'utilisateur est actif
        options.Cookie.HttpOnly = true;     // le JavaScript ne peut pas lire le cookie

        // Le compte a pu être supprimé depuis la connexion : dans ce cas, le cookie est refusé.
        options.Events.OnValidatePrincipal = async contexte =>
        {
            var userId = contexte.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var db = contexte.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            if (!await db.Utilisateurs.AnyAsync(u => u.Id == userId))
            {
                contexte.RejectPrincipal();
                await contexte.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

// ---------- Services métier (logique applicative, dossier Services) ----------
builder.Services.AddScoped<ICompteService, CompteService>();
builder.Services.AddScoped<ICategorieService, CategorieService>();
builder.Services.AddScoped<IFormationService, FormationService>();
builder.Services.AddScoped<ISessionService, SessionService>();
builder.Services.AddScoped<IFormateurService, FormateurService>();
builder.Services.AddScoped<IEtudiantService, EtudiantService>();
builder.Services.AddScoped<IInscriptionService, InscriptionService>();
builder.Services.AddScoped<IEvaluationService, EvaluationService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();

// ---------- Chatbot (Azure OpenAI) ----------
builder.Services.Configure<AzureOpenAIOptions>(builder.Configuration.GetSection(AzureOpenAIOptions.Section));
builder.Services.AddSingleton<IAssistantIA, AzureOpenAIAssistant>();
builder.Services.AddScoped<IChatbotService, ChatbotService>();

// Limite de messages envoyés au chatbot : 15 par minute et par adresse IP
// (évite les abus et protège le quota Azure OpenAI).
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("chat", contexte => RateLimitPartition.GetFixedWindowLimiter(
        contexte.Connection.RemoteIpAddress?.ToString() ?? "inconnu",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 15, Window = TimeSpan.FromMinutes(1) }));
});

// ---------- Langue : français (dates, nombres décimaux avec virgule) ----------
var fr = new CultureInfo("fr-FR");
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture(fr);
    options.SupportedCultures = new[] { fr };
    options.SupportedUICultures = new[] { fr };
});

Affichage.Devise = builder.Configuration["Application:Devise"] ?? "DH";

var app = builder.Build();

// Met la base à jour, crée le compte Admin et (en développement) les données de démo.
await DbSeeder.SeedAsync(app.Services, app.Configuration, app.Environment);

// ---------- Pipeline HTTP ----------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Pages d'erreur personnalisées (404, 403...)
app.UseStatusCodePagesWithReExecute("/Home/Statut/{0}");

app.UseHttpsRedirection();
app.UseRequestLocalization();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
