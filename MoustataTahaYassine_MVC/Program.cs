using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Identity;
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

// ---------- Identity (comptes, rôles) ----------
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false; // pas de caractère spécial obligatoire
    options.SignIn.RequireConfirmedAccount = false;
    options.User.RequireUniqueEmail = true;

    // Protection contre les attaques par force brute :
    // 5 essais ratés -> compte bloqué 5 minutes.
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.AllowedForNewUsers = true;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddErrorDescriber<FrenchIdentityErrorDescriber>() // messages d'erreur Identity en français
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
});

// ---------- Services métier (logique applicative, dossier Services) ----------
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

// Met la base à jour, crée les rôles, le compte Admin et (en développement) les données de démo.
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
