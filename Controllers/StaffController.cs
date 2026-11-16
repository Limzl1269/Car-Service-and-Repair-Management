using ElectronicRepairSystem.Data;
using ElectronicRepairSystem.Models;
using ElectronicRepairSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ElectronicRepairSystem.Controllers;

[Authorize(Roles = "Staff")]
public class StaffController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Dashboard() => View(await LoadDashboard());

    // AJAX: the dashboard re-fetches just its tables after a notification or a status change.
    public async Task<IActionResult> Tables() => PartialView("_Tables", await LoadDashboard());

    // AJAX: changes an appointment's status and records who did it in the repair log.
    [HttpPost]
    public async Task<IActionResult> UpdateStatus(int id, AppointmentStatus status, string? notes)
    {
        notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        var appointment = await db.Appointments.FindAsync(id);

        if (appointment == null) return NotFound("That appointment no longer exists.");
        if (!ModelState.IsValid || !Enum.IsDefined(status)) return BadRequest("Please choose a valid status.");
        if (notes?.Length > 500) return BadRequest("Notes must be 500 characters or fewer.");
        if (appointment.Status == status && notes == null) return BadRequest("Choose a different status or add a note.");

        appointment.Status = status;
        db.RepairLogs.Add(new RepairLog { AppointmentId = id, StaffId = User.Id(), Status = status, Notes = notes });
        await db.SaveChangesAsync();
        return Ok();
    }

    // AJAX: records a pay-at-counter payment and logs who took it.
    // One-way on purpose: a paid invoice is never set back to unpaid.
    [HttpPost]
    public async Task<IActionResult> MarkPaid(int id)
    {
        var invoice = await db.Invoices.Include(i => i.Appointment).FirstOrDefaultAsync(i => i.AppointmentId == id);
        if (invoice == null) return NotFound("That appointment no longer exists.");
        if (invoice.PaymentStatus == PaymentStatus.Paid) return BadRequest("This invoice is already paid.");

        invoice.PaymentStatus = PaymentStatus.Paid;
        invoice.PaymentDate = DateTime.Now;
        db.RepairLogs.Add(new RepairLog
        {
            AppointmentId = id,
            StaffId = User.Id(),
            Status = invoice.Appointment.Status,
            Notes = "Payment received at the counter.",
        });
        await db.SaveChangesAsync();
        return Ok();
    }

    private async Task<DashboardViewModel> LoadDashboard() => new(
        await db.Appointments
            .Include(a => a.Customer)
            .Include(a => a.DeviceModel)
            .Include(a => a.Invoice)
            .Include(a => a.Parts).ThenInclude(p => p.SparePart)
            .OrderByDescending(a => a.AppointmentDate)
            .ToListAsync(),
        await db.RepairLogs
            .Include(l => l.Staff)
            .Include(l => l.Appointment).ThenInclude(a => a.Customer)
            .Include(l => l.Appointment).ThenInclude(a => a.DeviceModel)
            .OrderByDescending(l => l.LoggedAt)
            .ToListAsync(),
        await db.SpareParts
            .Include(p => p.DeviceModel)
            .Where(p => p.StockQuantity <= SparePart.LowStockThreshold)
            .OrderBy(p => p.StockQuantity).ThenBy(p => p.PartName)
            .ToListAsync());
}
