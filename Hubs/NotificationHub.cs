using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ElectronicRepairSystem.Hubs;

// Real-time channel to the staff dashboard. The server pushes two events:
// "NewAppointment" and "StockAlert". Only staff can connect, so Clients.All means "all staff".
[Authorize(Roles = "Staff")]
public class NotificationHub : Hub;
