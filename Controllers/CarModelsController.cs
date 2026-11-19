using CarServiceAndRepairManagement.Data;
using CarServiceAndRepairManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarServiceAndRepairManagement.Controllers;

// Module 6: Car Type Management. These records are the only choices in the customers' vehicle form.
[Authorize(Roles = "Staff")]
public class CarModelsController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index() => View(await db.CarModels
        .Include(m => m.Vehicles)
        .OrderBy(m => m.Brand).ThenBy(m => m.ModelName)
        .ToListAsync());

    // One form for both: no id adds a model, an id edits that model.
    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return View(new CarModel());
        return await db.CarModels.FindAsync(id) is { } carModel ? View(carModel) : NotFound();
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int? id, CarModel model)
    {
        var carModel = id == null ? new CarModel() : await db.CarModels.FindAsync(id);
        if (carModel == null) return NotFound();

        var brand = model.Brand?.Trim() ?? "";
        var name = model.ModelName?.Trim() ?? "";
        // ToLower() so "kamry" and "Kamry" count as the same model (SQLite compares text exactly).
        if (ModelState.IsValid && await db.CarModels.AnyAsync(m => m.CarModelId != carModel.CarModelId
                && m.Brand.ToLower() == brand.ToLower() && m.ModelName.ToLower() == name.ToLower()))
            ModelState.AddModelError(nameof(model.ModelName), "This model is already in the list.");
        if (!ModelState.IsValid) return View(model);

        carModel.Brand = brand;
        carModel.ModelName = name;
        carModel.BodyType = model.BodyType.Trim();
        if (id == null) db.CarModels.Add(carModel);
        await db.SaveChangesAsync();

        TempData["Success"] = $"{carModel.DisplayName} {(id == null ? "added" : "saved")}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        if (await db.CarModels.FindAsync(id) is not { } carModel) return NotFound();

        if (await db.Vehicles.AnyAsync(v => v.CarModelId == id))
        {
            TempData["Error"] = $"Customers have a {carModel.DisplayName} in their garage, so it cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }

        db.CarModels.Remove(carModel);
        await db.SaveChangesAsync();
        TempData["Success"] = $"{carModel.DisplayName} deleted.";
        return RedirectToAction(nameof(Index));
    }
}
