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
        var schedule = await CheckSchedule(model, package?.DurationMinutes ?? Workshop.InspectionMinutes);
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
        var schedule = await CheckSchedule(model, Workshop.InspectionMinutes);
        if (schedule == null) return await RepairForm(model);

        var customer = (await db.Customers.FindAsync(User.Id()))!;
        var appointment = await NewAppointment(AppointmentType.Repair, schedule.Value, Workshop.DiagnosticFee);
        appointment.IssueCategory = model.IssueCategory;
        appointment.IssueDescription = model.IssueDescription.Trim();
        appointment.Payments.Add(Payment.For(PaymentPurpose.DiagnosticFee, Workshop.DiagnosticFee, 0, model.PaymentMethod!.Value, 0));
        return await Confirm(appointment, customer);
    }

    // ---------- Shared ----------

    // AJAX: the slots of one day with how many bays are still free, and whether the job is done by closing time.
    // package is the chosen service; without one the slot is for a repair inspection.
    [HttpGet]
    public async Task<IActionResult> Slots(string date, int? package)
    {
        if (!Format.TryParseDay(date, out var day)) return BadRequest("Enter the date as dd/mm/yyyy.");
        if (DayError(day) is { } error) return BadRequest(error);

        var minutes = await JobMinutes(package);
        var booked = await BookedPerSlot(day);
        return Json(Workshop.Slots.Select(time => new
        {
            value = time.ToString(@"hh\:mm"),
            label = time.Slot(),
            free = Math.Max(0, Workshop.BaysPerSlot - booked.GetValueOrDefault(time)),
            past = day.Add(time) <= DateTime.Now,
            fits = Workshop.Fits(time, minutes),
        }));
    }

    // ---------- Moving a booking (customer, before check-in) ----------

    [HttpGet]
    public async Task<IActionResult> Reschedule(int id) =>
        await Changeable(id) is { } appointment ? RescheduleForm(appointment, new SlotViewModel()) : RedirectToAction("Index", "Appointments");

    [HttpPost]
    public async Task<IActionResult> Reschedule(int id, SlotViewModel model)
    {
        if (await Changeable(id) is not { } appointment) return RedirectToAction("Index", "Appointments");

        var when = ModelState.IsValid ? await CheckSlot(model, appointment.ServicePackage?.DurationMinutes ?? Workshop.InspectionMinutes) : null;
        if (when == appointment.ScheduledAt)
        {
            ModelState.AddModelError(nameof(model.Slot), "That is already your booking time. Pick a different day or slot.");
            when = null;
        }
        if (when == null) return RescheduleForm(appointment, model);

        var from = appointment.ScheduledAt;
        appointment.ScheduledAt = when.Value;
        appointment.Logs.Add(new AppointmentLog { ActorName = appointment.Customer.FullName, Message = $"Moved by the customer from {from.Stamp()} to {when.Value.Stamp()}" });
        await db.SaveChangesAsync();
        await hub.BookingMoved(appointment, from);

        TempData["Success"] = $"Booking moved to {when.Value.Stamp()}. Your E-Pass stays the same.";
        return RedirectToAction("Details", "Appointments", new { id });
    }

    // The customer's own booking, only while it can still be moved (not yet checked in).
    private async Task<Appointment?> Changeable(int id)
    {
        var customerId = User.Id();
        var appointment = await db.Appointments.Include(a => a.Customer).Include(a => a.Vehicle).ThenInclude(v => v.CarModel).Include(a => a.ServicePackage)
            .FirstOrDefaultAsync(a => a.AppointmentId == id && a.CustomerId == customerId);
        if (appointment is { CanChange: false })
            TempData["Error"] = "This booking can no longer be moved. Once the car is checked in, call the service desk.";
        return appointment is { CanChange: true } ? appointment : null;
    }

    private IActionResult RescheduleForm(Appointment appointment, SlotViewModel model)
    {
        PrepareDates();
        ViewBag.Appointment = appointment;
        return View("Reschedule", model);
    }

    private static string? DayError(DateTime day) =>
        day < DateTime.Today ? "That date has passed. Pick today or a later date."
        : day > DateTime.Today.AddDays(Workshop.BookingWindowDays) ? $"We take bookings up to {Workshop.BookingWindowDays} days ahead."
        : !Workshop.IsOpenOn(day) ? "We are closed on Sundays. Pick another day."
        : null;

    // Cancelled bookings no longer hold a bay.
    private async Task<Dictionary<TimeSpan, int>> BookedPerSlot(DateTime day)
    {
        var next = day.AddDays(1);
        var times = await db.Appointments.Where(a => a.ScheduledAt >= day && a.ScheduledAt < next && a.Status != AppointmentStatus.Cancelled)
            .Select(a => a.ScheduledAt).ToListAsync();
        return times.GroupBy(t => t.TimeOfDay).ToDictionary(g => g.Key, g => g.Count());
    }

    // How long the job takes: the service package's length, or the repair inspection.
    private async Task<int> JobMinutes(int? packageId) =>
        packageId != null && await db.ServicePackages.FindAsync(packageId) is { } package ? package.DurationMinutes : Workshop.InspectionMinutes;

    // Checks the car, date and slot (the browser checks too, but this is the rule that counts).
    // Adds model errors and returns the booking time and car only when everything is valid.
    private async Task<(DateTime When, Vehicle Vehicle)?> CheckSchedule(ScheduleViewModel model, int minutes)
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
            .Where(a => a.VehicleId == vehicle.VehicleId && a.Status != AppointmentStatus.Completed && a.Status != AppointmentStatus.Cancelled)
            .Select(a => a.ReferenceCode).FirstOrDefaultAsync();
        if (openBooking != null)
            ModelState.AddModelError(nameof(model.VehicleId), $"{vehicle.PlateNumber} already has an open booking ({openBooking}). Book it again once that visit is completed.");

        var when = await CheckSlot(model, minutes);
        return when != null && ModelState.IsValid ? (when.Value, vehicle) : null;
    }

    // The date and slot rules shared by new bookings and moved ones. Adds a model error and returns null when one fails.
    private async Task<DateTime?> CheckSlot(SlotViewModel model, int minutes)
    {
        if (!Format.TryParseDay(model.Date, out var day))
            ModelState.AddModelError(nameof(model.Date), "Enter a real date as dd/mm/yyyy.");
        else if (DayError(day) is { } dayError)
            ModelState.AddModelError(nameof(model.Date), dayError);
        else if (!TimeSpan.TryParseExact(model.Slot, @"hh\:mm", null, out var time) || !Workshop.Slots.Contains(time))
            ModelState.AddModelError(nameof(model.Slot), "Pick one of the listed time slots.");
        else if (day.Add(time) <= DateTime.Now)
            ModelState.AddModelError(nameof(model.Slot), "That time has already passed today. Pick a later slot.");
        else if (!Workshop.Fits(time, minutes))
            ModelState.AddModelError(nameof(model.Slot), $"This job takes about {minutes / 60.0:0.#} hours, so it would run past closing at 6:00 PM. Pick an earlier slot.");
        else if ((await BookedPerSlot(day)).GetValueOrDefault(time) >= Workshop.BaysPerSlot)
            ModelState.AddModelError(nameof(model.Slot), "That slot has just filled up. Pick another time.");
        else
            return day.Add(time);

        return null;
    }

    private async Task<Appointment> NewAppointment(AppointmentType type, (DateTime When, Vehicle Vehicle) schedule, decimal baseCharge)
    {
        // Unambiguous characters only (no 0/O or 1/I), so a code read out over the counter is typed right.
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        string code;
        do code = "TAC-" + RandomNumberGenerator.GetString(alphabet, 6);
        while (await db.Appointments.AnyAsync(a => a.ReferenceCode == code));

        var appointment = new Appointment
        {
            ReferenceCode = code, Type = type, CustomerId = schedule.Vehicle.CustomerId, Vehicle = schedule.Vehicle,
            ScheduledAt = schedule.When, BaseCharge = baseCharge,
        };
        appointment.MoveTo(AppointmentStatus.Booked);
        return appointment;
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
        PrepareDates();
    }

    private void PrepareDates()
    {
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
