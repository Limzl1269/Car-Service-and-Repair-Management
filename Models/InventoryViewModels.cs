using System.ComponentModel.DataAnnotations;

namespace ElectronicRepairSystem.Models;

public class DeviceViewModel
{
    [Required, StringLength(50)]
    public string Brand { get; set; } = "";

    [Required, StringLength(80), Display(Name = "Model name")]
    public string ModelName { get; set; } = "";
}

public class PartViewModel
{
    [Required(ErrorMessage = "Please choose a device model."), Display(Name = "Device model")]
    public int? DeviceModelId { get; set; }

    [Required, StringLength(100), Display(Name = "Part name")]
    public string PartName { get; set; } = "";

    [Required, Display(Name = "Unit price (RM)")]
    [Range(0.01, 100000, ErrorMessage = "Enter a price between RM 0.01 and RM 100,000.")]
    public decimal? UnitPrice { get; set; }

    [Required, Display(Name = "Stock quantity")]
    [Range(0, 100000, ErrorMessage = "Enter a whole number between 0 and 100,000.")]
    public int? StockQuantity { get; set; }
}
