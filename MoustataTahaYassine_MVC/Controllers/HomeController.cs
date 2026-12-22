using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MoustataTahaYassine_MVC.Models;
using MoustataTahaYassine_MVC.Services;

namespace MoustataTahaYassine_MVC.Controllers;

public class HomeController : BaseController
{
    private readonly IDashboardService _dashboard;

    public HomeController(IDashboardService dashboard)
    {
        _dashboard = dashboard;
    }

    // Page d'accueil : chiffres clés, catégories et formations populaires lus dans la base
    public async Task<IActionResult> Index()
    {
        return View(await _dashboard.AccueilAsync());
    }

    public IActionResult Privacy()
    {
        return View();
    }

    // Pages d'erreur HTTP (404, 403...) : voir UseStatusCodePagesWithReExecute dans Program.cs
    [Route("Home/Statut/{code:int}")]
    public IActionResult Statut(int code)
    {
        Response.StatusCode = code;
        return View(code);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
