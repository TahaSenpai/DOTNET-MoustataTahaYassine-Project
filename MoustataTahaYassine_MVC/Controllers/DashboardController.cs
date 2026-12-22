using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Services;

namespace MoustataTahaYassine_MVC.Controllers;

// Tableau de bord de l'administrateur (indicateurs + graphiques).
[Authorize(Roles = Roles.Admin)]
public class DashboardController : BaseController
{
    private readonly IDashboardService _dashboard;

    public DashboardController(IDashboardService dashboard)
    {
        _dashboard = dashboard;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _dashboard.ConstruireAsync());
    }
}
