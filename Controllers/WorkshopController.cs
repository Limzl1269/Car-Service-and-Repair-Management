using CarServiceAndRepairManagement.Data;
using CarServiceAndRepairManagement.Hubs;
using CarServiceAndRepairManagement.Models;
using CarServiceAndRepairManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace CarServiceAndRepairManagement.Controllers;

// The staff side of an appointment: workshop history, QR check-in, live status stages,
// parts used (deducted from inventory), the repair invoice and counter payments.
[Authorize(Roles = "Staff")]
public class WorkshopController(AppDbContext db, IHubContext<WorkshopHub> hub) : Controller
{
    // All appointments, newest first, with search and filters.
    public async Task<IActionResult> Index(string? q, AppointmentStatus? status, AppointmentType? type)
    {
        var query = db.Appointments
            .Include(a => a.Customer)
            .Include(a => a.Vehicle).ThenInclude(v => v.CarModel)
            .Include(a => a.ServicePackage)
            .Include(a => a.Parts)
            .Include(a => a.Payments)
            .AsSplitQuery();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToUpper();
            query = query.Where(a => a.ReferenceCode.Contains(term) || a.Vehicle.PlateNumber.Contains(term) || a.Customer.FullName.ToUpper().Contains(term));
        }
        if (status != null) query = query.Where(a => a.Status == status);
        if (type != null) query = query.Where(a => a.Type == type);

        return View(await query.OrderByDescending(a => a.ScheduledAt).Take(200).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        if (await Load(id) is not { } appointment) return NotFound();
        ViewBag.Parts = await db.Parts.OrderBy(p => p.Category).ThenBy(p => p.Name).ToListAsync();
        return View(appointment);
    }

    [HttpPost]
    public async Task<IActionResult> UpdateStatus(int id, AppointmentStatus status, string? note)
    {
        if (await Load(id) is not { } a) return NotFound();
        note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();

        var error =
            a.Status == AppointmentStatus.Completed ? "This appointment is completed and closed."
            : a.IsCancelled ? "The customer cancelled this booking."
            : !Appointment.Stages.Contains(status) ? "Choose one of the listed stages."
            : note?.Length > 300 ? "Keep the note to 300 characters."
            : status == a.Status && note == null ? "Choose a different stage, or add a note."
            : status >= AppointmentStatus.ReadyForPickup && a.IsRepair && !a.InvoiceFinal ? "Generate the final invoice before the car is ready for pickup."
            : status == AppointmentStatus.Completed && !a.IsSettled ? $"The customer still owes {(a.BalanceDue + a.AwaitingCounter).Rm()}. Take the payment before completing."
            : null;
        if (error != null) return Back(id, error);

        var changed = status != a.Status;
        a.MoveTo(status);
        var message = changed ? $"Your car is now at the {status.Label().ToLowerInvariant()} stage." : "The workshop added a note to your appointment.";
        if (status == AppointmentStatus.Completed)
        {
            var points = LoyaltyService.AwardForCompletion(a.Customer, a);
            message = points > 0 ? $"All done. You earned {points} loyalty points on this visit." : "All done. Thank you for coming in.";
        }
        Log(a, (changed ? $"Stage set to {status.Label()}" : "Note") + (note != null ? $": {note}" : ""));
        await db.SaveChangesAsync();
        await hub.AppointmentUpdated(a, note != null ? $"{message} Note: {note}" : message);

        TempData["Success"] = changed ? $"{a.ReferenceCode} moved to {status.Label()}. The customer sees it now." : "Note saved.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // Module 3: logging a part on a job takes it out of stock straight away.
    [HttpPost]
    public async Task<IActionResult> AddPart(int id, int partId, int quantity)
    {
        if (await Load(id) is not { } a) return NotFound();
        var part = await db.Parts.FindAsync(partId);

        var error =
            Locked(a) ?? (part == null ? "Choose a part from the list."
            : quantity is < 1 or > 50 ? "Enter a quantity from 1 to 50."
            : quantity > part.QuantityInStock ? $"Only {part.QuantityInStock} of {part.Name} in stock."
            : null);
        if (error != null) return Back(id, error);

        var before = part!.QuantityInStock;
        part.QuantityInStock -= quantity;
        var line = a.Parts.FirstOrDefault(p => p.PartId == partId);
        if (line == null) a.Parts.Add(new AppointmentPart { Part = part, Quantity = quantity, UnitPrice = part.UnitPrice });
        else line.Quantity += quantity;
        Log(a, $"Used {quantity} x {part.Name}");

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Back(id, "The stock of that part changed a moment ago. Try again.");
        }
        await hub.LowStockIfNeeded(part, before);

        TempData["Success"] = $"{quantity} x {part.Name} logged. {part.QuantityInStock} left in stock.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // Puts a wrongly logged part back on the shelf.
    [HttpPost]
    public async Task<IActionResult> RemovePart(int id, int partId)
    {
        if (await Load(id) is not { } a) return NotFound();
        var line = a.Parts.FirstOrDefault(p => p.PartId == partId);

        var error = Locked(a) ?? (line == null ? "That part is not on this job." : null);
        if (error != null) return Back(id, error);

        line!.Part.QuantityInStock += line.Quantity;
        a.Parts.Remove(line);
        Log(a, $"Returned {line.Quantity} x {line.Part.Name} to stock");
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Back(id, "The stock of that part changed a moment ago. Try again.");
        }

        TempData["Success"] = $"{line.Part.Name} returned to stock.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // Module 5: labour and notes; "finalize" locks the repair invoice and tells the customer what is left to pay.
    // On a service appointment only the notes are saved.
    [HttpPost]
    public async Task<IActionResult> SaveInvoice(int id, InvoiceViewModel model, bool finalize)
    {
        if (await Load(id) is not { } a) return NotFound();

        var error =
            Locked(a) ?? (!ModelState.IsValid ? ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage
            : finalize && !a.IsRepair ? "Service appointments have a fixed price and no final invoice."
            : finalize && model.LaborCost == null ? "Enter the labour cost, or 0, before generating the invoice."
            : null);
        if (error != null) return Back(id, error);

        if (a.IsRepair) a.LaborCost = model.LaborCost;
        a.MechanicNotes = string.IsNullOrWhiteSpace(model.MechanicNotes) ? null : model.MechanicNotes.Trim();

        if (finalize)
        {
            a.InvoiceFinalizedAt = DateTime.Now;
            Log(a, $"Final invoice: parts {a.PartsTotal.Rm()}, labour {(a.LaborCost ?? 0).Rm()}, total {a.TotalCharge.Rm()}, balance {a.BalanceDue.Rm()}");
        }
        else Log(a, "Labour and notes saved");
        await db.SaveChangesAsync();

        if (finalize)
            await hub.AppointmentUpdated(a, a.BalanceDue > 0
                ? $"Your final invoice is ready. Balance to pay: {a.BalanceDue.Rm()}."
                : "Your final invoice is ready. Nothing more to pay.");
        TempData["Success"] = finalize ? $"Final invoice generated. Balance due: {a.BalanceDue.Rm()}." : "Saved.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> MarkPaid(int id, int paymentId)
    {
        if (await Load(id) is not { } a) return NotFound();
        var payment = a.Payments.FirstOrDefault(p => p.PaymentId == paymentId);
        if (payment == null) return Back(id, "That payment is not on this appointment.");
        if (payment.Status != PaymentStatus.Pending)
            return Back(id, payment.Status == PaymentStatus.Paid ? "That payment is already settled." : "That payment was called off when the booking was cancelled.");

        payment.Status = PaymentStatus.Paid;
        payment.PaidAt = DateTime.Now;
        Log(a, $"{payment.Amount.Rm()} received at the counter ({payment.Purpose.Label().ToLowerInvariant()})");
        await db.SaveChangesAsync();

        TempData["Success"] = $"{payment.Amount.Rm()} marked as paid.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // Extra feature 3: scan the E-Pass (or type its code) to open the appointment and check the car in.
    [HttpGet]
    public async Task<IActionResult> CheckIn()
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        return View(await db.Appointments
            .Include(a => a.Customer)
            .Include(a => a.Vehicle).ThenInclude(v => v.CarModel)
            .Where(a => a.Status == AppointmentStatus.Booked && a.ScheduledAt >= today && a.ScheduledAt < tomorrow)
            .OrderBy(a => a.ScheduledAt)
            .ToListAsync());
    }

    [HttpPost]
    public async Task<IActionResult> CheckIn(string? code)
    {
        code = (code ?? "").Trim().ToUpperInvariant();
        var id = await db.Appointments.Where(a => a.ReferenceCode == code).Select(a => (int?)a.AppointmentId).FirstOrDefaultAsync();
        if (id == null || await Load(id.Value) is not { } a)
        {
            TempData["Error"] = code.Length == 0 ? "Scan an E-Pass or type its reference code." : $"No booking found for {code}.";
            return RedirectToAction(nameof(CheckIn));
        }

        if (a.IsCancelled)
            TempData["Error"] = $"{a.ReferenceCode} was cancelled by the customer, so it cannot be checked in.";
        else if (a.Status == AppointmentStatus.Booked)
        {
            a.MoveTo(AppointmentStatus.CheckedIn);
            Log(a, "Checked in at the service desk");
            await db.SaveChangesAsync();
            await hub.AppointmentUpdated(a, "Your car is checked in. We will update this page as the work moves along.");
            TempData["Success"] = $"{a.Vehicle.PlateNumber} checked in.";
        }
        else TempData["Info"] = $"{a.ReferenceCode} is already at the {a.Status.Label().ToLowerInvariant()} stage.";

        return RedirectToAction(nameof(Details), new { id = a.AppointmentId });
    }

    private Task<Appointment?> Load(int id) => db.Appointments
        .Include(a => a.Customer)
        .Include(a => a.Vehicle).ThenInclude(v => v.CarModel)
        .Include(a => a.ServicePackage)
        .Include(a => a.Parts).ThenInclude(p => p.Part)
        .Include(a => a.Payments)
        .Include(a => a.Logs)
        .AsSplitQuery()
        .FirstOrDefaultAsync(a => a.AppointmentId == id);

    // Parts and the invoice stop changing once the bill is final or the job is closed.
    private static string? Locked(Appointment a) =>
        a.Status == AppointmentStatus.Completed ? "This appointment is completed and closed."
        : a.IsCancelled ? "The customer cancelled this booking."
        : a.InvoiceFinal ? "The final invoice has been generated, so parts and labour are locked."
        : null;

    private void Log(Appointment a, string message) =>
        a.Logs.Add(new AppointmentLog { StaffId = User.Id(), ActorName = User.Identity!.Name!, Message = message });

    private RedirectToActionResult Back(int id, string error)
    {
        TempData["Error"] = error;
        return RedirectToAction(nameof(Details), new { id });
    }
}
