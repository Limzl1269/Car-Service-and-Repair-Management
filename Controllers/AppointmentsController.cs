using CarServiceAndRepairManagement.Data;
using CarServiceAndRepairManagement.Hubs;
using CarServiceAndRepairManagement.Models;
using CarServiceAndRepairManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace CarServiceAndRepairManagement.Controllers;

// The customer's side of an appointment: dashboard, live tracker, E-Pass, receipt and paying the repair balance.
[Authorize(Roles = "Customer")]
public class AppointmentsController(AppDbContext db, IHubContext<WorkshopHub> hub) : Controller
{
    // The customer's dashboard.
    public async Task<IActionResult> Index()
    {
        var id = User.Id();
        var appointments = await Full().Where(a => a.CustomerId == id).OrderByDescending(a => a.ScheduledAt).ToListAsync();
        return View(new CustomerDashboardViewModel(
            (await db.Customers.FindAsync(id))!,
            appointments.Where(a => !a.IsClosed).OrderBy(a => a.ScheduledAt).ToList(),
            appointments.Where(a => a.IsClosed).ToList(),
            await db.LoyaltyTransactions.Where(t => t.CustomerId == id).OrderByDescending(t => t.CreatedAt).Take(8).ToListAsync(),
            await db.Vehicles.CountAsync(v => v.CustomerId == id && !v.IsArchived)));
    }

    public async Task<IActionResult> Details(int id) =>
        await Mine(id) is { } appointment ? DetailsView(appointment, new SettleViewModel()) : NotFound();

    // Module 5: pay what is left on a repair once the final invoice is ready.
    [HttpPost]
    public async Task<IActionResult> Settle(int id, SettleViewModel model)
    {
        if (await Mine(id) is not { } appointment) return NotFound();
        var customer = appointment.Customer;
        var due = appointment.BalanceDue;

        if (due <= 0)
        {
            TempData["Error"] = "There is nothing left to pay on this appointment.";
            return RedirectToAction(nameof(Details), new { id });
        }
        if (ModelState.IsValid && LoyaltyService.CheckRedemption(model.PointsToRedeem, customer.LoyaltyPoints, due) is { } pointsError)
            ModelState.AddModelError(nameof(model.PointsToRedeem), pointsError);
        if (!ModelState.IsValid) return DetailsView(appointment, model);

        var payment = Payment.For(PaymentPurpose.FinalBalance, due, model.PointsToRedeem, model.PaymentMethod!.Value,
            LoyaltyService.DiscountFor(model.PointsToRedeem));
        appointment.Payments.Add(payment);
        LoyaltyService.Redeem(customer, appointment, model.PointsToRedeem);
        appointment.Logs.Add(new AppointmentLog
        {
            ActorName = customer.FullName,
            Message = payment.Status == PaymentStatus.Paid
                ? $"Balance of {payment.Amount.Rm()} paid by {payment.Method.Label().ToLowerInvariant()}"
                : $"Will pay the balance of {payment.Amount.Rm()} at the counter",
        });
        await db.SaveChangesAsync();
        await hub.BalancePaid(appointment, payment);

        TempData["Success"] = payment.Status == PaymentStatus.Paid
            ? "Payment received. Your updated receipt is ready to download."
            : $"Noted. Please pay {payment.Amount.Rm()} at the counter when you collect your car.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // Calls off a booking before the car is checked in: online payments are refunded in full, a counter payment is
    // dropped, points used come back, and the bay is freed (BookedPerSlot skips cancelled bookings).
    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        if (await Mine(id) is not { } appointment) return NotFound();
        if (!appointment.CanChange || appointment.Parts.Count > 0)
        {
            TempData["Error"] = "This booking can no longer be cancelled online. Please call the service desk.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var refunded = 0m;
        foreach (var payment in appointment.Payments)
        {
            if (payment.Status == PaymentStatus.Paid) { payment.Status = PaymentStatus.Refunded; refunded += payment.Amount; }
            else if (payment.Status == PaymentStatus.Pending) payment.Status = PaymentStatus.Cancelled;
        }
        var points = appointment.Payments.Sum(p => p.PointsRedeemed);
        LoyaltyService.Return(appointment.Customer, appointment, points);
        appointment.Status = AppointmentStatus.Cancelled;
        appointment.Logs.Add(new AppointmentLog
        {
            ActorName = appointment.Customer.FullName,
            Message = "Cancelled by the customer" + (refunded > 0 ? $", {refunded.Rm()} refunded" : ""),
        });
        await db.SaveChangesAsync();
        await hub.BookingCancelled(appointment);

        TempData["Success"] = string.Join(" ", new[]
        {
            "Booking cancelled.",
            refunded > 0 ? $"{refunded.Rm()} will be refunded to the card or bank account you paid with." : null,
            points > 0 ? $"Your {points} loyalty points are back in your account." : null,
        }.OfType<string>());
        return RedirectToAction(nameof(Details), new { id });
    }

    // The PDF is generated on request from the current state, so it is always up to date.
    public async Task<IActionResult> Receipt(int id) =>
        await Mine(id) is { } appointment
            ? File(PdfService.Receipt(appointment), "application/pdf", $"{appointment.ReferenceCode}.pdf")
            : NotFound();

    private IQueryable<Appointment> Full() => db.Appointments
        .Include(a => a.Customer)
        .Include(a => a.Vehicle).ThenInclude(v => v.CarModel)
        .Include(a => a.ServicePackage)
        .Include(a => a.Parts).ThenInclude(p => p.Part)
        .Include(a => a.Payments)
        .AsSplitQuery();

    // Only ever loads an appointment that belongs to the signed-in customer.
    private Task<Appointment?> Mine(int id)
    {
        var customerId = User.Id();
        return Full().FirstOrDefaultAsync(a => a.AppointmentId == id && a.CustomerId == customerId);
    }

    private IActionResult DetailsView(Appointment appointment, SettleViewModel settle)
    {
        ViewBag.Settle = settle;
        return View("Details", appointment);
    }
}
