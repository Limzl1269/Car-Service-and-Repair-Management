using System.Diagnostics;
using CarServiceAndRepairManagement.Data;
using CarServiceAndRepairManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarServiceAndRepairManagement.Controllers;

public class HomeController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Packages = await db.ServicePackages.OrderBy(p => p.ServicePackageId).ToListAsync();
        ViewBag.Lineup = await db.CarModels.OrderBy(m => m.Brand).ThenBy(m => m.ModelName).ToListAsync();
        return View();
    }

    public IActionResult About() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
