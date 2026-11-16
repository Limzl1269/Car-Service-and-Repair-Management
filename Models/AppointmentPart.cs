using Microsoft.EntityFrameworkCore;

namespace ElectronicRepairSystem.Models;

// Bridge table (many-to-many) between appointments and spare parts, with a composite key.
[PrimaryKey(nameof(AppointmentId), nameof(SparePartId))]
public class AppointmentPart
{
    public int AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;
    public int SparePartId { get; set; }
    public SparePart SparePart { get; set; } = null!;

    // Price at the time of booking, so old invoices stay correct when catalogue prices change.
    public decimal UnitPrice { get; set; }
}
