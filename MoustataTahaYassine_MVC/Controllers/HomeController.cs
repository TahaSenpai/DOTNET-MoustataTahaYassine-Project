using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Models;
using MoustataTahaYassine_MVC.ViewModels;
using System.Diagnostics;

namespace MoustataTahaYassine_MVC.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _context;

    public HomeController(AppDbContext context)
    {
        _context = context;
    }

    // Page d'accueil : affiche les chiffres clés lus dans la base
    public async Task<IActionResult> Index()
    {
        var model = new HomeViewModel
        {
            NbFormations = await _context.Formations.CountAsync(),
            NbFormateurs = await _context.Formateurs.CountAsync(),
            NbEtudiants = await _context.Etudiants.CountAsync(),
            NbInscriptions = await _context.Inscriptions.CountAsync()
        };
        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
