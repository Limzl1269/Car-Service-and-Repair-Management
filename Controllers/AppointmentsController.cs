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
            appointments.Where(a => a.Status != AppointmentStatus.Completed).OrderBy(a => a.ScheduledAt).ToList(),
            appointments.Where(a => a.Status == AppointmentStatus.Completed).ToList(),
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
