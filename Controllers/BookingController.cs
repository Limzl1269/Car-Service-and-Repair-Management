using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using ElectronicRepairSystem.Data;
using ElectronicRepairSystem.Hubs;
using ElectronicRepairSystem.Models;
using ElectronicRepairSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace ElectronicRepairSystem.Controllers;

[Authorize(Roles = "Customer")]
public class BookingController(AppDbContext db, IHubContext<NotificationHub> hub) : Controller
{
    // The step-1 form is kept in TempData (an encrypted cookie) until the booking is confirmed.
    private const string DraftKey = "BookingDraft";

    // My appointments
    public async Task<IActionResult> Index()
    {
        var customerId = User.Id();
        return View(await db.Appointments
            .Where(a => a.CustomerId == customerId)
            .Include(a => a.DeviceModel)
            .Include(a => a.Invoice)
            .OrderByDescending(a => a.AppointmentDate)
            .ToListAsync());
    }

    // Step 1: device, components (or diagnostic), date and time
    [HttpGet]
    public Task<IActionResult> Create() => Form(Draft() ?? new BookingViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(BookingViewModel model)
    {
        if (ModelState.IsValid && (await BuildAppointment(model)).Error is { } error)
            ModelState.AddModelError("", error);
        if (!ModelState.IsValid) return await Form(model);

        TempData[DraftKey] = JsonSerializer.Serialize(model);
        return RedirectToAction(nameof(Checkout));
    }

    // AJAX: components for the chosen device with their live stock level
    [HttpGet]
    public async Task<IActionResult> Parts(int deviceModelId) => Json(await db.SpareParts
        .Where(p => p.DeviceModelId == deviceModelId)
        .OrderBy(p => p.PartName)
        .Select(p => new { id = p.SparePartId, name = p.PartName, price = p.UnitPrice, stock = p.StockQuantity })
        .ToListAsync());

    // Step 2: contact details and payment
    [HttpGet]
    public async Task<IActionResult> Checkout()
    {
        if (Draft() is not { } draft) return RedirectToAction(nameof(Create));
        var (appointment, error) = await BuildAppointment(draft);
        if (appointment == null) return BackToStepOne(error);

        var customer = (await db.Customers.FindAsync(User.Id()))!;
        ViewBag.Appointment = appointment;
        return View(new CheckoutViewModel { FullName = customer.FullName, Email = customer.Email, PhoneNumber = customer.PhoneNumber });
    }

    [HttpPost]
    public async Task<IActionResult> Checkout(CheckoutViewModel model)
    {
        if (Draft() is not { } draft) return RedirectToAction(nameof(Create));
        var (appointment, error) = await BuildAppointment(draft);
        if (appointment == null) return BackToStepOne(error);

        // A diagnostic has nothing to pay online: the fee is charged at the store.
        if (appointment.IsDiagnosticOnly) model.PaymentMethod = PaymentMethod.Counter;
        if (model.PaymentMethod == PaymentMethod.Card) ValidateCard(model);
        if (!ModelState.IsValid)
        {
            ViewBag.Appointment = appointment;
            return View(model);
        }

        var paidNow = model.PaymentMethod == PaymentMethod.Card;
        var (subTotal, tax, total) = Invoice.Totals(appointment.Parts.Select(p => p.UnitPrice));
        appointment.CustomerId = User.Id();
        appointment.Invoice = new Invoice
        {
            BillingName = model.FullName.Trim(),
            BillingPhone = model.PhoneNumber.Trim(),
            BillingEmail = model.Email.Trim(),
            SubTotal = subTotal,
            TaxAmount = tax,
            GrandTotal = total,
            PaymentMethod = model.PaymentMethod!.Value,
            PaymentStatus = paidNow ? PaymentStatus.Paid : PaymentStatus.Unpaid,
            PaymentDate = paidNow ? DateTime.Now : null,
        };
        foreach (var line in appointment.Parts) line.SparePart.StockQuantity--;
        db.Appointments.Add(appointment);

        try
        {
            await db.SaveChangesAsync(); // appointment, invoice and stock are saved together or not at all
        }
        catch (DbUpdateConcurrencyException)
        {
            return BackToStepOne("Stock changed while you were checking out. Please review your selection.");
        }
        TempData.Remove(DraftKey);

        // Real-time pop-ups on the staff dashboard
        var device = appointment.DeviceModel.DisplayName;
        await hub.Clients.All.SendAsync("NewAppointment", $"{appointment.Invoice.BillingName} booked {device} for {appointment.When}.");
        foreach (var part in appointment.Parts.Select(p => p.SparePart).Where(p => p.StockQuantity <= SparePart.LowStockThreshold))
        {
            await hub.Clients.All.SendAsync("StockAlert", part.StockQuantity == 0
                ? $"{device} {part.PartName} is out of stock."
                : $"{device} {part.PartName} is running low ({part.StockQuantity} left).");
        }

        TempData["Success"] = "Booking confirmed. See you at the workshop!";
        return RedirectToAction(nameof(Receipt), new { id = appointment.AppointmentId });
    }

    public async Task<IActionResult> Receipt(int id) =>
        await Mine(id) is { } appointment ? View(appointment) : NotFound();

    // The e-invoice PDF is generated on request, never stored.
    public async Task<IActionResult> DownloadInvoice(int id) =>
        await Mine(id) is { } appointment
            ? File(InvoicePdf.Generate(appointment), "application/pdf", $"{appointment.Invoice!.Number}.pdf")
            : NotFound();

    // Loads one appointment only if it belongs to the logged-in customer.
    private Task<Appointment?> Mine(int id)
    {
        var customerId = User.Id();
        return db.Appointments
            .Include(a => a.DeviceModel)
            .Include(a => a.Invoice)
            .Include(a => a.Parts).ThenInclude(p => p.SparePart)
            .FirstOrDefaultAsync(a => a.AppointmentId == id && a.CustomerId == customerId);
    }

    private BookingViewModel? Draft() =>
        TempData.Peek(DraftKey) is string json ? JsonSerializer.Deserialize<BookingViewModel>(json) : null;

    private IActionResult BackToStepOne(string? error)
    {
        TempData["Error"] = error;
        return RedirectToAction(nameof(Create));
    }

    private async Task<IActionResult> Form(BookingViewModel model)
    {
        var devices = await db.DeviceModels.OrderBy(d => d.Brand).ThenBy(d => d.ModelName).ToListAsync();
        ViewBag.Devices = new SelectList(devices, nameof(DeviceModel.DeviceModelId), nameof(DeviceModel.ModelName),
            model.DeviceModelId, nameof(DeviceModel.Brand));
        return View("Create", model);
    }

    // Turns the step-1 form into an unsaved appointment. Runs again at every step because
    // stock and the clock keep moving: a part can sell out, or the chosen slot can pass.
    private async Task<(Appointment? Appointment, string? Error)> BuildAppointment(BookingViewModel model)
    {
        var device = await db.DeviceModels.FindAsync(model.DeviceModelId);
        if (device == null) return (null, "Please select your device model.");

        var when = model.Date!.Value.Date.AddHours(model.Hour!.Value);
        if (when <= DateTime.Now) return (null, "That date and time has already passed. Please pick a later slot.");

        var appointment = new Appointment
        {
            DeviceModel = device,
            AppointmentDate = when,
            IsDiagnosticOnly = model.IsDiagnosticOnly,
            IssueDescription = model.IssueDescription?.Trim(),
        };
        if (model.IsDiagnosticOnly) return (appointment, null);

        var partIds = model.PartIds.Distinct().ToList();
        var parts = await db.SpareParts
            .Where(p => p.DeviceModelId == device.DeviceModelId && partIds.Contains(p.SparePartId))
            .ToListAsync();
        if (parts.Count == 0 || parts.Count != partIds.Count)
            return (null, "Select at least one component to replace, or choose the in-store diagnostic.");
        if (parts.FirstOrDefault(p => p.StockQuantity <= 0) is { } soldOut)
            return (null, $"{soldOut.PartName} is out of stock. Please update your selection.");

        appointment.Parts = parts.Select(p => new AppointmentPart { SparePart = p, UnitPrice = p.UnitPrice }).ToList();
        return (appointment, null);
    }

    // shortcut: simulated payment. The card is format-checked only, then discarded; nothing is charged.
    // Replace with a real payment gateway before taking real money.
    private void ValidateCard(CheckoutViewModel model)
    {
        if (!Regex.IsMatch(model.CardNumber?.Replace(" ", "") ?? "", @"^\d{13,19}$"))
            ModelState.AddModelError(nameof(model.CardNumber), "Enter a valid card number (13 to 19 digits).");

        var validExpiry = DateTime.TryParseExact(model.CardExpiry, "MM/yy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var expiry)
            && expiry.AddMonths(1) > DateTime.Today; // a card is valid until the end of its expiry month
        if (!validExpiry)
            ModelState.AddModelError(nameof(model.CardExpiry), "Enter an expiry date in the future, as MM/YY.");

        if (!Regex.IsMatch(model.CardCvv ?? "", @"^\d{3,4}$"))
            ModelState.AddModelError(nameof(model.CardCvv), "Enter the 3 or 4 digit security code.");
    }
}
