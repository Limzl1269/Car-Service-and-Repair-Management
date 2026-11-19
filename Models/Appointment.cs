using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace CarServiceAndRepairManagement.Models;

public enum AppointmentType { Service, Repair }

// The order matters: the live tracker shows every stage up to the current one as done.
public enum AppointmentStatus
{
    Booked,
    [Display(Name = "Checked in")] CheckedIn,
    Diagnosing,
    [Display(Name = "Waiting for parts")] WaitingForParts,
    [Display(Name = "In progress")] InProgress,
    [Display(Name = "Ready for pickup")] ReadyForPickup,
    Completed,
}

[Index(nameof(ReferenceCode), IsUnique = true)]
public class Appointment
{
    public int AppointmentId { get; set; }

    // Printed on the E-Pass and encoded in its QR code, e.g. TAC-7K3M9Q.
    [StringLength(12)] public string ReferenceCode { get; set; } = "";
    public AppointmentType Type { get; set; }
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public int VehicleId { get; set; }
    public Vehicle Vehicle { get; set; } = null!;

    // Service only
    public int? ServicePackageId { get; set; }
    public ServicePackage? ServicePackage { get; set; }

    // Repair only
    [StringLength(30)] public string? IssueCategory { get; set; }
    [StringLength(1000)] public string? IssueDescription { get; set; }
    public decimal? LaborCost { get; set; }
    public DateTime? InvoiceFinalizedAt { get; set; }

    [StringLength(1000)] public string? MechanicNotes { get; set; }
    public DateTime ScheduledAt { get; set; }
    public AppointmentStatus Status { get; set; }

    // The package price or the diagnostic fee, copied at booking so later price changes never alter this bill.
    public decimal BaseCharge { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public List<AppointmentPart> Parts { get; set; } = [];
    public List<Payment> Payments { get; set; } = [];
    public List<AppointmentLog> Logs { get; set; } = [];

    // ---- Calculated, not stored. The money values need Parts and Payments loaded. ----

    public bool IsRepair => Type == AppointmentType.Repair;
    public bool InvoiceFinal => InvoiceFinalizedAt != null;
    public decimal PartsTotal => Parts.Sum(p => p.UnitPrice * p.Quantity);

    // Parts used on a service are covered by the fixed package price; a repair bills them once the invoice is final.
    public decimal TotalCharge => BaseCharge + (IsRepair && InvoiceFinal ? PartsTotal + (LaborCost ?? 0) : 0);

    // Everything already accounted for: paid, owed at the counter, or knocked off with points.
    public decimal Covered => Payments.Sum(p => p.Amount + p.Discount);
    public decimal BalanceDue => Math.Max(0, TotalCharge - Covered);
    public decimal AwaitingCounter => Payments.Where(p => p.Status == PaymentStatus.Pending).Sum(p => p.Amount);
    public bool IsSettled => BalanceDue == 0 && AwaitingCounter == 0;

    public string Title => IsRepair ? $"Repair: {IssueCategory ?? "General fault"}" : ServicePackage?.Name ?? "Service";
}

// Parts used on an appointment. One row per part; logging the same part again adds to its quantity.
[PrimaryKey(nameof(AppointmentId), nameof(PartId))]
public class AppointmentPart
{
    public int AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;
    public int PartId { get; set; }
    public Part Part { get; set; } = null!;
    public int Quantity { get; set; }

    // Price when it was logged, so the invoice does not change if the catalogue price does.
    public decimal UnitPrice { get; set; }
}

// Audit trail of everything done to an appointment. Kept when a staff account is deleted (StaffId becomes null).
public class AppointmentLog
{
    public int AppointmentLogId { get; set; }
    public int AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;
    public int? StaffId { get; set; }
    public Staff? Staff { get; set; }
    [StringLength(100)] public string ActorName { get; set; } = "";
    [StringLength(500)] public string Message { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
