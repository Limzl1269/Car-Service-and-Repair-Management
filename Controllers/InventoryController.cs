using CarServiceAndRepairManagement.Data;
using CarServiceAndRepairManagement.Hubs;
using CarServiceAndRepairManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace CarServiceAndRepairManagement.Controllers;

// Module 3: Inventory Management. Stock also drops when parts are logged on a job (WorkshopController.AddPart).
[Authorize(Roles = "Staff")]
public class InventoryController(AppDbContext db, IHubContext<WorkshopHub> hub) : Controller
{
    public async Task<IActionResult> Index(string? q, string? category, bool low = false)
    {
        var query = db.Parts.AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToUpper();
            query = query.Where(p => p.Name.ToUpper().Contains(term) || p.Sku.Contains(term));
        }
        if (!string.IsNullOrEmpty(category)) query = query.Where(p => p.Category == category);
        if (low) query = query.Where(p => p.QuantityInStock <= p.LowStockThreshold);
        return View(await query.OrderBy(p => p.Category).ThenBy(p => p.Name).ToListAsync());
    }

    // One form for both: no id adds a part, an id edits that part.
    [HttpGet]
    public async Task<IActionResult> Part(int? id)
    {
        if (id == null) return View(new Part());
        if (await db.Parts.FindAsync(id) is not { } part) return NotFound();
        ViewBag.OriginalStock = part.QuantityInStock;
        return View(part);
    }

    [HttpPost]
    // originalStock is the quantity the form was opened with. EF checks it on save, so if a part was logged on a job
    // while the form was open, the save is refused instead of writing back the old number.
    public async Task<IActionResult> Part(int? id, Part model, int? originalStock)
    {
        var part = id == null ? new Part() : await db.Parts.FindAsync(id);
        if (part == null) return NotFound();
        if (id != null && originalStock != null) db.Entry(part).Property(p => p.QuantityInStock).OriginalValue = originalStock.Value;

        model.Sku = model.Sku?.Trim().ToUpperInvariant() ?? "";
        if (ModelState.IsValid && !Workshop.PartCategories.Contains(model.Category))
            ModelState.AddModelError(nameof(model.Category), "Choose one of the listed categories.");
        if (ModelState.IsValid && await db.Parts.AnyAsync(p => p.Sku == model.Sku && p.PartId != part.PartId))
            ModelState.AddModelError(nameof(model.Sku), "Another part already uses this SKU.");
        ViewBag.OriginalStock = originalStock;
        if (!ModelState.IsValid) return View(model);

        var before = part.QuantityInStock;
        part.Name = model.Name.Trim();
        part.Category = model.Category;
        part.Sku = model.Sku;
        part.QuantityInStock = model.QuantityInStock;
        part.LowStockThreshold = model.LowStockThreshold;
        part.UnitPrice = model.UnitPrice;
        if (id == null) db.Parts.Add(part);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Show the stock as it is now, so saving again (after checking) goes through.
            var current = await db.Parts.AsNoTracking().Where(p => p.PartId == part.PartId).Select(p => p.QuantityInStock).FirstAsync();
            ViewBag.OriginalStock = current;
            ModelState.AddModelError("", $"Someone logged this part on a job while you were editing. The stock is now {current}. Check the quantity and save again.");
            return View(model);
        }
        if (id != null) await hub.LowStockIfNeeded(part, before);

        TempData["Success"] = $"{part.Name} {(id == null ? "added" : "saved")}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        if (await db.Parts.FindAsync(id) is not { } part) return NotFound();

        // A part that was used on a job is a line on that customer's receipt, so it stays.
        if (await db.AppointmentParts.AnyAsync(line => line.PartId == id))
        {
            TempData["Error"] = $"{part.Name} appears on past jobs, so it cannot be deleted. Set its stock to 0 instead.";
            return RedirectToAction(nameof(Index));
        }

        db.Parts.Remove(part);
        await db.SaveChangesAsync();
        TempData["Success"] = $"{part.Name} deleted.";
        return RedirectToAction(nameof(Index));
    }
}
