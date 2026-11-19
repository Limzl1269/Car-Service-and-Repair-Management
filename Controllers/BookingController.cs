using System.Security.Cryptography;
using CarServiceAndRepairManagement.Data;
using CarServiceAndRepairManagement.Hubs;
using CarServiceAndRepairManagement.Models;
using CarServiceAndRepairManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace CarServiceAndRepairManagement.Controllers;

// Module 4 (Service appointments, fixed price paid in full) and Module 5 (Repair appointments, diagnostic fee up front).
// Both share the schedule rules: a car from the garage, a future date as dd/mm/yyyy, and a slot with a free bay.
[Authorize(Roles = "Customer")]
public class BookingController(AppDbContext db, IHubContext<WorkshopHub> hub) : Controller
{
    // ---------- Module 4: service ----------

    [HttpGet]
    public async Task<IActionResult> Service(int? package)
    {
        if (!await HasVehicle()) return ToGarage(nameof(Service));
        return await ServiceForm(new ServiceBookingViewModel { ServicePackageId = package });
    }

    [HttpPost]
    public async Task<IActionResult> Service(ServiceBookingViewModel model)
    {
        var customer = (await db.Customers.FindAsync(User.Id()))!;
        var package = await db.ServicePackages.FindAsync(model.ServicePackageId);
        if (ModelState.IsValid && package == null)
            ModelState.AddModelError(nameof(model.ServicePackageId), "Choose one of the listed packages.");
        if (ModelState.IsValid && LoyaltyService.CheckRedemption(model.PointsToRedeem, customer.LoyaltyPoints, package!.Price) is { } pointsError)
            ModelState.AddModelError(nameof(model.PointsToRedeem), pointsError);
        var schedule = await CheckSchedule(model);
        if (schedule == null) return await ServiceForm(model);

        var appointment = await NewAppointment(AppointmentType.Service, schedule.Value, package!.Price);
        appointment.ServicePackage = package;
        appointment.Payments.Add(Payment.For(PaymentPurpose.ServicePackage, package.Price, model.PointsToRedeem,
            model.PaymentMethod!.Value, LoyaltyService.DiscountFor(model.PointsToRedeem)));
        LoyaltyService.Redeem(customer, appointment, model.PointsToRedeem);
        return await Confirm(appointment, customer);
    }

    // ---------- Module 5: repair ----------

    [HttpGet]
    public async Task<IActionResult> Repair()
    {
        if (!await HasVehicle()) return ToGarage(nameof(Repair));
        return await RepairForm(new RepairBookingViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Repair(RepairBookingViewModel model)
    {
        if (ModelState.IsValid && model.IssueCategory != null && !Workshop.IssueCategories.Contains(model.IssueCategory))
            ModelState.AddModelError(nameof(model.IssueCategory), "Choose one of the listed areas, or leave it empty.");
        var schedule = await CheckSchedule(model);
        if (schedule == null) return await RepairForm(model);

        var customer = (await db.Customers.FindAsync(User.Id()))!;
        var appointment = await NewAppointment(AppointmentType.Repair, schedule.Value, Workshop.DiagnosticFee);
        appointment.IssueCategory = model.IssueCategory;
        appointment.IssueDescription = model.IssueDescription.Trim();
        appointment.Payments.Add(Payment.For(PaymentPurpose.DiagnosticFee, Workshop.DiagnosticFee, 0, model.PaymentMethod!.Value, 0));
        return await Confirm(appointment, customer);
    }

    // ---------- Shared ----------

    // AJAX: the slots of one day with how many bays are still free.
    [HttpGet]
    public async Task<IActionResult> Slots(string date)
    {
        if (!Format.TryParseDay(date, out var day)) return BadRequest("Enter the date as dd/mm/yyyy.");
        if (DayError(day) is { } error) return BadRequest(error);

        var booked = await BookedPerSlot(day);
        return Json(Workshop.Slots.Select(time => new
        {
            value = time.ToString(@"hh\:mm"),
            label = time.Slot(),
            free = Math.Max(0, Workshop.BaysPerSlot - booked.GetValueOrDefault(time)),
            past = day.Add(time) <= DateTime.Now,
        }));
    }

    private static string? DayError(DateTime day) =>
        day < DateTime.Today ? "That date has passed. Pick today or a later date."
        : day > DateTime.Today.AddDays(Workshop.BookingWindowDays) ? $"We take bookings up to {Workshop.BookingWindowDays} days ahead."
        : !Workshop.IsOpenOn(day) ? "We are closed on Sundays. Pick another day."
        : null;

    private async Task<Dictionary<TimeSpan, int>> BookedPerSlot(DateTime day)
    {
        var next = day.AddDays(1);
        var times = await db.Appointments.Where(a => a.ScheduledAt >= day && a.ScheduledAt < next).Select(a => a.ScheduledAt).ToListAsync();
        return times.GroupBy(t => t.TimeOfDay).ToDictionary(g => g.Key, g => g.Count());
    }

    // Checks the car, date and slot (the browser checks too, but this is the rule that counts).
    // Adds model errors and returns the booking time and car only when everything is valid.
    private async Task<(DateTime When, Vehicle Vehicle)?> CheckSchedule(ScheduleViewModel model)
    {
        if (!ModelState.IsValid) return null;

        var customerId = User.Id();
        var vehicle = await db.Vehicles.Include(v => v.CarModel)
            .FirstOrDefaultAsync(v => v.VehicleId == model.VehicleId && v.CustomerId == customerId && !v.IsArchived);
        if (vehicle == null)
        {
            ModelState.AddModelError(nameof(model.VehicleId), "Choose one of your vehicles.");
            return null;
        }

        var openBooking = await db.Appointments
            .Where(a => a.VehicleId == vehicle.VehicleId && a.Status != AppointmentStatus.Completed)
            .Select(a => a.ReferenceCode).FirstOrDefaultAsync();
        if (openBooking != null)
            ModelState.AddModelError(nameof(model.VehicleId), $"{vehicle.PlateNumber} already has an open booking ({openBooking}). Book it again once that visit is completed.");

        if (!Format.TryParseDay(model.Date, out var day))
            ModelState.AddModelError(nameof(model.Date), "Enter a real date as dd/mm/yyyy.");
        else if (DayError(day) is { } dayError)
            ModelState.AddModelError(nameof(model.Date), dayError);
        else if (!TimeSpan.TryParseExact(model.Slot, @"hh\:mm", null, out var time) || !Workshop.Slots.Contains(time))
            ModelState.AddModelError(nameof(model.Slot), "Pick one of the listed time slots.");
        else if (day.Add(time) <= DateTime.Now)
            ModelState.AddModelError(nameof(model.Slot), "That time has already passed today. Pick a later slot.");
        else if ((await BookedPerSlot(day)).GetValueOrDefault(time) >= Workshop.BaysPerSlot)
            ModelState.AddModelError(nameof(model.Slot), "That slot has just filled up. Pick another time.");
        else if (ModelState.IsValid)
            return (day.Add(time), vehicle);

        return null;
    }

    private async Task<Appointment> NewAppointment(AppointmentType type, (DateTime When, Vehicle Vehicle) schedule, decimal baseCharge)
    {
        // Unambiguous characters only (no 0/O or 1/I), so a code read out over the counter is typed right.
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        string code;
        do code = "TAC-" + RandomNumberGenerator.GetString(alphabet, 6);
        while (await db.Appointments.AnyAsync(a => a.ReferenceCode == code));

        return new Appointment
        {
            ReferenceCode = code, Type = type, CustomerId = schedule.Vehicle.CustomerId, Vehicle = schedule.Vehicle,
            ScheduledAt = schedule.When, Status = AppointmentStatus.Booked, BaseCharge = baseCharge,
        };
    }

    private async Task<IActionResult> Confirm(Appointment appointment, Customer customer)
    {
        appointment.Logs.Add(new AppointmentLog { ActorName = customer.FullName, Message = $"Booked online for {appointment.ScheduledAt.Stamp()}" });
        db.Appointments.Add(appointment);
        await db.SaveChangesAsync();

        await hub.NewBooking(appointment);
        TempData["Success"] = "Booking confirmed. Show the QR E-Pass at the service desk when you arrive.";
        return RedirectToAction("Details", "Appointments", new { id = appointment.AppointmentId });
    }

    private Task<bool> HasVehicle()
    {
        var id = User.Id();
        return db.Vehicles.AnyAsync(v => v.CustomerId == id && !v.IsArchived);
    }

    private IActionResult ToGarage(string action)
    {
        TempData["Info"] = "Add your car first. Every booking is made for a car in your garage.";
        return RedirectToAction("Vehicle", "Garage", new { returnUrl = Url.Action(action) });
    }

    // The car, date and slot choices that the service and repair forms share.
    private async Task PrepareScheduleForm(ScheduleViewModel model)
    {
        var id = User.Id();
        var vehicles = await db.Vehicles.Include(v => v.CarModel).Where(v => v.CustomerId == id && !v.IsArchived).OrderBy(v => v.PlateNumber).ToListAsync();
        model.VehicleId ??= vehicles.Count == 1 ? vehicles[0].VehicleId : null;
        ViewBag.Vehicles = new SelectList(vehicles.Select(v => new { v.VehicleId, v.Label }), "VehicleId", "Label", model.VehicleId);
        ViewBag.MinDate = DateTime.Today.Day();
        ViewBag.MaxDate = DateTime.Today.AddDays(Workshop.BookingWindowDays).Day();
    }

    private async Task<IActionResult> ServiceForm(ServiceBookingViewModel model)
    {
        await PrepareScheduleForm(model);
        ViewBag.Packages = await db.ServicePackages.OrderBy(p => p.ServicePackageId).ToListAsync();
        ViewBag.Points = (await db.Customers.FindAsync(User.Id()))!.LoyaltyPoints;
        return View("Service", model);
    }

    private async Task<IActionResult> RepairForm(RepairBookingViewModel model)
    {
        await PrepareScheduleForm(model);
        return View("Repair", model);
    }
}
