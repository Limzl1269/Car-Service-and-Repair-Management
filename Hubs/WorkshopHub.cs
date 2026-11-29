using CarServiceAndRepairManagement.Models;
using CarServiceAndRepairManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace CarServiceAndRepairManagement.Hubs;

// Real-time channel. Staff join the "staff" group (pop-up notices); each customer joins their own group
// (live status tracker). The server only pushes; browsers never call the hub.
[Authorize]
public class WorkshopHub : Hub
{
    public const string StaffGroup = "staff";

    public static string CustomerGroup(int customerId) => $"customer-{customerId}";

    public override async Task OnConnectedAsync()
    {
        var user = Context.User!;
        await Groups.AddToGroupAsync(Context.ConnectionId, user.IsInRole("Staff") ? StaffGroup : CustomerGroup(user.Id()));
        await base.OnConnectedAsync();
    }
}

// Every message the server sends, so the wording lives in one place. Plain text only (shown with textContent).
public static class WorkshopNotifications
{
    private static Task ToStaff(IHubContext<WorkshopHub> hub, string kind, string title, string message, string url) =>
        hub.Clients.Group(WorkshopHub.StaffGroup).SendAsync("StaffNotice", new { kind, title, message, url });

    public static Task NewBooking(this IHubContext<WorkshopHub> hub, Appointment a) =>
        ToStaff(hub, "info", a.IsRepair ? "New repair booking" : "New service booking",
            $"{a.ReferenceCode}: {a.Vehicle.Label}, {a.ScheduledAt.Stamp()}.", $"/Workshop/Details/{a.AppointmentId}");

    public static Task BalancePaid(this IHubContext<WorkshopHub> hub, Appointment a, Payment p) =>
        ToStaff(hub, "info", "Balance settled",
            $"{a.ReferenceCode}: {p.Amount.Rm()} by {p.Method.Label().ToLowerInvariant()}.", $"/Workshop/Details/{a.AppointmentId}");

    // Sent whenever a change leaves a part at or below its threshold, including each further drop while it is low.
    public static Task LowStockIfNeeded(this IHubContext<WorkshopHub> hub, Part part, int quantityBefore) =>
        part.QuantityInStock < quantityBefore && part.IsLow
            ? ToStaff(hub, "warning", part.QuantityInStock == 0 ? "Out of stock" : "Low stock",
                $"{part.Name} ({part.Sku}): {part.QuantityInStock} left, threshold {part.LowStockThreshold}.", "/Inventory")
            : Task.CompletedTask;

    public static Task BookingMoved(this IHubContext<WorkshopHub> hub, Appointment a, DateTime from) =>
        ToStaff(hub, "info", "Booking moved",
            $"{a.ReferenceCode}: {a.Vehicle.Label}, from {from.Stamp()} to {a.ScheduledAt.Stamp()}.", $"/Workshop/Details/{a.AppointmentId}");

    public static Task BookingCancelled(this IHubContext<WorkshopHub> hub, Appointment a) =>
        ToStaff(hub, "warning", "Booking cancelled",
            $"{a.ReferenceCode}: {a.Vehicle.Label}, {a.ScheduledAt.Stamp()}. The bay is free again.", $"/Workshop/Details/{a.AppointmentId}");

    // Moves the customer's live tracker and shows them a short notice. reached[i] says whether the car went through stage i.
    public static Task AppointmentUpdated(this IHubContext<WorkshopHub> hub, Appointment a, string message) =>
        hub.Clients.Group(WorkshopHub.CustomerGroup(a.CustomerId)).SendAsync("AppointmentUpdated",
            new
            {
                id = a.AppointmentId, stage = (int)a.Status, status = a.Status.ToString(), label = a.Status.Label(), message,
                reached = Appointment.Stages.Select(a.HasReached).ToArray(),
            });
}
