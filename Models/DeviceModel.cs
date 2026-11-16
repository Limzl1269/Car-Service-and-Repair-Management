using System.ComponentModel.DataAnnotations;

namespace ElectronicRepairSystem.Models;

// Catalogue of devices the workshop can repair. Customers pick one when booking.
public class DeviceModel
{
    public int DeviceModelId { get; set; }
    [StringLength(50)] public string Brand { get; set; } = "";
    [StringLength(80)] public string ModelName { get; set; } = "";

    public List<SparePart> SpareParts { get; set; } = [];

    public string DisplayName => $"{Brand} {ModelName}";
}
