using System.ComponentModel.DataAnnotations;

namespace ElectronicRepairSystem.Models;

public class SparePart
{
    // At or below this many units, staff get a low-stock alert.
    public const int LowStockThreshold = 3;

    public int SparePartId { get; set; }
    public int DeviceModelId { get; set; }
    public DeviceModel DeviceModel { get; set; } = null!;
    [StringLength(100)] public string PartName { get; set; } = "";
    public decimal UnitPrice { get; set; }

    // Concurrency check: if two customers buy the last unit at once, the second save fails instead of overselling.
    [ConcurrencyCheck] public int StockQuantity { get; set; }
}
