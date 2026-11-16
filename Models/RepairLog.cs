using System.ComponentModel.DataAnnotations;

namespace ElectronicRepairSystem.Models;

// One row each time a staff member updates an appointment: the repair history shown on the dashboard.
public class RepairLog
{
    public int RepairLogId { get; set; }
    public int AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;
    public int StaffId { get; set; }
    public Staff Staff { get; set; } = null!;
    public AppointmentStatus Status { get; set; }
    [StringLength(500)] public string? Notes { get; set; }
    public DateTime LoggedAt { get; set; } = DateTime.Now;
}
