using System.ComponentModel.DataAnnotations;

namespace ElectronicRepairSystem.Models;

public enum AppointmentStatus { Pending, Ongoing, Done }

public class Appointment
{
    public int AppointmentId { get; set; }
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public int DeviceModelId { get; set; }
    public DeviceModel DeviceModel { get; set; } = null!;
    public DateTime AppointmentDate { get; set; }

    // True when the customer chose the in-store diagnostic instead of picking parts.
    public bool IsDiagnosticOnly { get; set; }
    [StringLength(500)] public string? IssueDescription { get; set; }
    public AppointmentStatus Status { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public List<AppointmentPart> Parts { get; set; } = [];
    public Invoice? Invoice { get; set; }
    public List<RepairLog> RepairLogs { get; set; } = [];

    public string When => AppointmentDate.ToString("ddd, dd MMM yyyy, h:mm tt");
}
