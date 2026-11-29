using System.Text.RegularExpressions;
using CarServiceAndRepairManagement.Data;
using CarServiceAndRepairManagement.Models;
using CarServiceAndRepairManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CarServiceAndRepairManagement.Controllers;

// Module 1: Customer Management (My Garage). A customer needs at least one car here before booking.
[Authorize(Roles = "Customer")]
public class GarageController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var id = User.Id();
        return View(await db.Vehicles
            .Include(v => v.CarModel)
            .Include(v => v.Appointments)
            .Where(v => v.CustomerId == id && !v.IsArchived)
            .OrderBy(v => v.PlateNumber)
            .ToListAsync());
    }

    // AJAX: the models of one brand, straight from Car Type Management.
    [HttpGet]
    public async Task<IActionResult> Models(string brand) => Json(await db.CarModels
        .Where(m => m.Brand == brand)
        .OrderBy(m => m.ModelName)
        .Select(m => new { id = m.CarModelId, name = m.ModelName, body = m.BodyType })
        .ToListAsync());

    // One form for both: no id adds a car, an id edits that car.
    [HttpGet]
    public async Task<IActionResult> Vehicle(int? id, string? returnUrl)
    {
        var model = new VehicleViewModel { Brand = Workshop.Brand };
        if (id != null)
        {
            if (await Mine(id.Value) is not { } vehicle) return NotFound();
            model = new VehicleViewModel
            {
                Brand = vehicle.CarModel.Brand, CarModelId = vehicle.CarModelId, PlateNumber = vehicle.PlateNumber, Year = vehicle.Year, Color = vehicle.Color,
            };
        }
        return await Form(model, returnUrl);
    }

    [HttpPost]
    public async Task<IActionResult> Vehicle(int? id, VehicleViewModel model, string? returnUrl)
    {
        var vehicle = id == null ? new Vehicle { CustomerId = User.Id() } : await Mine(id.Value);
        if (vehicle == null) return NotFound();

        var plate = NormalisePlate(model.PlateNumber);
        if (ModelState.IsValid)
        {
            if (!await db.CarModels.AnyAsync(m => m.CarModelId == model.CarModelId && m.Brand == model.Brand))
                ModelState.AddModelError(nameof(model.CarModelId), "Choose a model from the list.");
            if (model.Year < 1990 || model.Year > DateTime.Today.Year + 1)
                ModelState.AddModelError(nameof(model.Year), $"Enter a year from 1990 to {DateTime.Today.Year + 1}.");
            if (await db.Vehicles.AnyAsync(v => v.PlateNumber == plate && !v.IsArchived && v.VehicleId != vehicle.VehicleId))
                ModelState.AddModelError(nameof(model.PlateNumber), "This plate is already registered to a garage here. Call us if it is your car.");
        }
        if (!ModelState.IsValid) return await Form(model, returnUrl);

        vehicle.CarModelId = model.CarModelId!.Value;
        vehicle.PlateNumber = plate;
        vehicle.Year = model.Year!.Value;
        vehicle.Color = model.Color.Trim();
        if (id == null) db.Vehicles.Add(vehicle);
        await db.SaveChangesAsync();

        TempData["Success"] = id == null ? $"{plate} is in your garage." : $"{plate} updated.";
        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Remove(int id)
    {
        if (await Mine(id) is not { } vehicle) return NotFound();

        var statuses = await db.Appointments.Where(a => a.VehicleId == id).Select(a => a.Status).ToListAsync();
        if (statuses.Any(s => s is not (AppointmentStatus.Completed or AppointmentStatus.Cancelled)))
        {
            TempData["Error"] = $"{vehicle.PlateNumber} has an open booking. It can be removed once that visit is completed.";
            return RedirectToAction(nameof(Index));
        }

        // A car with past visits is archived so its receipts still show it; a car never booked is deleted.
        if (statuses.Count > 0) vehicle.IsArchived = true;
        else db.Vehicles.Remove(vehicle);
        await db.SaveChangesAsync();

        TempData["Success"] = $"{vehicle.PlateNumber} removed from your garage.";
        return RedirectToAction(nameof(Index));
    }

    private Task<Vehicle?> Mine(int id)
    {
        var customerId = User.Id();
        return db.Vehicles.Include(v => v.CarModel).FirstOrDefaultAsync(v => v.VehicleId == id && v.CustomerId == customerId && !v.IsArchived);
    }

    private async Task<IActionResult> Form(VehicleViewModel model, string? returnUrl)
    {
        ViewBag.Brands = await db.CarModels.Select(m => m.Brand).Distinct().OrderBy(b => b).ToListAsync();
        ViewBag.Models = new SelectList(await db.CarModels.Where(m => m.Brand == model.Brand).OrderBy(m => m.ModelName).ToListAsync(),
            nameof(CarModel.CarModelId), nameof(CarModel.ModelName), model.CarModelId);
        ViewBag.ReturnUrl = returnUrl;
        return View("Vehicle", model);
    }

    // "vke4821" and "VKE  4821" both become "VKE 4821".
    private static string NormalisePlate(string plate)
    {
        var compact = Regex.Replace(plate.ToUpperInvariant(), @"\s+", "");
        var match = Regex.Match(compact, @"^([A-Z]+)(\d+)([A-Z]?)$");
        if (!match.Success) return compact;

        var lettersAndDigits = $"{match.Groups[1]} {match.Groups[2]}";
        return match.Groups[3].Length > 0 ? $"{lettersAndDigits} {match.Groups[3]}" : lettersAndDigits;
    }
}
