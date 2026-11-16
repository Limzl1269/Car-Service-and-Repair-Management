using ElectronicRepairSystem.Data;
using ElectronicRepairSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ElectronicRepairSystem.Controllers;

// Staff-only CRUD for the catalogue: device models (grouped by brand) and their spare parts.
[Authorize(Roles = "Staff")]
public class InventoryController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index() => View(await db.DeviceModels
        .Include(d => d.SpareParts)
        .OrderBy(d => d.Brand).ThenBy(d => d.ModelName)
        .ToListAsync());

    // ---------- Device models ----------
    // A brand is just the Brand text on a device: typing a new one creates a new brand group.

    // One form for both: no id = add a device, with an id = edit that device.
    [HttpGet]
    public async Task<IActionResult> Device(int? id)
    {
        var model = new DeviceViewModel();
        if (id != null)
        {
            if (await db.DeviceModels.FindAsync(id) is not { } device) return NotFound();
            model = new DeviceViewModel { Brand = device.Brand, ModelName = device.ModelName };
        }
        return await DeviceForm(model);
    }

    [HttpPost]
    public async Task<IActionResult> Device(int? id, DeviceViewModel model)
    {
        var device = id == null ? new DeviceModel() : await db.DeviceModels.FindAsync(id);
        if (device == null) return NotFound();

        var brand = model.Brand?.Trim() ?? "";
        var name = model.ModelName?.Trim() ?? "";
        // ToLower() makes the comparison ignore case (SQLite compares text exactly by default).
        if (ModelState.IsValid && await db.DeviceModels.AnyAsync(d =>
                d.DeviceModelId != id && d.Brand.ToLower() == brand.ToLower() && d.ModelName.ToLower() == name.ToLower()))
            ModelState.AddModelError(nameof(model.ModelName), "This device model already exists.");
        if (!ModelState.IsValid) return await DeviceForm(model);

        // Reuse an existing brand's spelling, so "apple" joins the "Apple" group instead of starting a second one.
        device.Brand = await db.DeviceModels.Where(d => d.Brand.ToLower() == brand.ToLower()).Select(d => d.Brand).FirstOrDefaultAsync() ?? brand;
        device.ModelName = name;
        if (id == null) db.DeviceModels.Add(device);
        await db.SaveChangesAsync();

        TempData["Success"] = $"{device.DisplayName} was {(id == null ? "added" : "updated")}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteDevice(int id)
    {
        if (await db.DeviceModels.FindAsync(id) is not { } device) return NotFound();

        // Deleting a device also deletes everything that points at it, which would wipe customers'
        // appointments and invoices. So it is only allowed while no appointment uses the device.
        if (await db.Appointments.AnyAsync(a => a.DeviceModelId == id))
        {
            TempData["Error"] = $"{device.DisplayName} has customer appointments, so it cannot be deleted.";
        }
        else
        {
            db.DeviceModels.Remove(device); // its spare parts are removed with it
            await db.SaveChangesAsync();
            TempData["Success"] = $"{device.DisplayName} and its parts were deleted.";
        }
        return RedirectToAction(nameof(Index));
    }

    // ---------- Spare parts ----------

    // One form for both: no id = add a part (optionally pre-selecting a device), with an id = edit that part.
    [HttpGet]
    public async Task<IActionResult> Part(int? id, int? deviceModelId)
    {
        var model = new PartViewModel { DeviceModelId = deviceModelId };
        if (id != null)
        {
            if (await db.SpareParts.FindAsync(id) is not { } part) return NotFound();
            model = new PartViewModel
            {
                DeviceModelId = part.DeviceModelId,
                PartName = part.PartName,
                UnitPrice = part.UnitPrice,
                StockQuantity = part.StockQuantity,
            };
        }
        return await PartForm(model);
    }

    [HttpPost]
    public async Task<IActionResult> Part(int? id, PartViewModel model)
    {
        var part = id == null ? new SparePart() : await db.SpareParts.FindAsync(id);
        if (part == null) return NotFound();

        var name = model.PartName?.Trim() ?? "";
        if (ModelState.IsValid)
        {
            if (!await db.DeviceModels.AnyAsync(d => d.DeviceModelId == model.DeviceModelId))
                ModelState.AddModelError(nameof(model.DeviceModelId), "Please choose a device model.");
            else if (await db.SpareParts.AnyAsync(p =>
                         p.SparePartId != id && p.DeviceModelId == model.DeviceModelId && p.PartName.ToLower() == name.ToLower()))
                ModelState.AddModelError(nameof(model.PartName), "This device already has a part with that name.");
        }
        if (!ModelState.IsValid) return await PartForm(model);

        part.DeviceModelId = model.DeviceModelId!.Value;
        part.PartName = name;
        part.UnitPrice = model.UnitPrice!.Value;
        part.StockQuantity = model.StockQuantity!.Value;
        if (id == null) db.SpareParts.Add(part);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // A customer booked this part between loading and saving, so the stock we were about to overwrite is stale.
            ModelState.AddModelError("", "The stock changed while you were editing (a customer just booked this part). Check the quantity and save again.");
            return await PartForm(model);
        }

        TempData["Success"] = $"{name} was {(id == null ? "added" : "updated")}.";
        return RedirectToAction(nameof(Index));
    }

    // Adds units on top of the current stock. Done as one SQL UPDATE (stock = stock + n),
    // so the count stays right even if a customer books the same part at that moment.
    [HttpPost]
    public async Task<IActionResult> Restock(int id, int quantity)
    {
        if (await db.SpareParts.FindAsync(id) is not { } part) return NotFound();

        if (quantity is < 1 or > 10000)
        {
            TempData["Error"] = "Enter a whole number of units between 1 and 10,000.";
        }
        else
        {
            await db.SpareParts.Where(p => p.SparePartId == id)
                .ExecuteUpdateAsync(update => update.SetProperty(p => p.StockQuantity, p => p.StockQuantity + quantity));
            TempData["Success"] = $"Added {quantity} to {part.PartName}.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> DeletePart(int id)
    {
        if (await db.SpareParts.FindAsync(id) is not { } part) return NotFound();

        // A part on an appointment is a line on that customer's invoice, so it has to stay.
        if (await db.AppointmentParts.AnyAsync(line => line.SparePartId == id))
        {
            TempData["Error"] = $"{part.PartName} is on customer appointments, so it cannot be deleted. Set its stock to 0 to stop new bookings.";
        }
        else
        {
            await db.SpareParts.Where(p => p.SparePartId == id).ExecuteDeleteAsync();
            TempData["Success"] = $"{part.PartName} was deleted.";
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> DeviceForm(DeviceViewModel model)
    {
        ViewBag.Brands = await db.DeviceModels.Select(d => d.Brand).Distinct().OrderBy(b => b).ToListAsync();
        return View("Device", model);
    }

    private async Task<IActionResult> PartForm(PartViewModel model)
    {
        var devices = await db.DeviceModels.OrderBy(d => d.Brand).ThenBy(d => d.ModelName).ToListAsync();
        ViewBag.Devices = new SelectList(devices, nameof(DeviceModel.DeviceModelId), nameof(DeviceModel.ModelName),
            model.DeviceModelId, nameof(DeviceModel.Brand));
        return View("Part", model);
    }
}
