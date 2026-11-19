using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace CarServiceAndRepairManagement.Models;

// Car Type Management: the only models a customer can pick for a vehicle.
// Also used directly as the staff form model, so the validation lives here.
[Index(nameof(Brand), nameof(ModelName), IsUnique = true)]
public class CarModel
{
    public int CarModelId { get; set; }

    [Required, StringLength(40)]
    public string Brand { get; set; } = Workshop.Brand;

    [Required, StringLength(60), Display(Name = "Model name")]
    public string ModelName { get; set; } = "";

    [Required, StringLength(40), Display(Name = "Body type")]
    public string BodyType { get; set; } = "";

    public List<Vehicle> Vehicles { get; set; } = [];

    public string DisplayName => $"{Brand} {ModelName}";
}

// A customer's car. Removed cars that already have appointment history are archived, so old receipts keep their vehicle.
public class Vehicle
{
    public int VehicleId { get; set; }
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public int CarModelId { get; set; }
    public CarModel CarModel { get; set; } = null!;
    [StringLength(12)] public string PlateNumber { get; set; } = "";
    public int Year { get; set; }
    [StringLength(30)] public string Color { get; set; } = "";
    public bool IsArchived { get; set; }

    public List<Appointment> Appointments { get; set; } = [];

    public string Label => $"{CarModel.DisplayName}, {PlateNumber}";
}

// Fixed-price routine maintenance. Seeded only; there is no staff screen for packages.
public class ServicePackage
{
    public int ServicePackageId { get; set; }
    [StringLength(80)] public string Name { get; set; } = "";
    [StringLength(300)] public string Summary { get; set; } = "";
    public decimal Price { get; set; }
    public int DurationMinutes { get; set; }

    // What the job covers, one item per line.
    public string Includes { get; set; } = "";

    public string[] IncludedItems => Includes.Split('\n', StringSplitOptions.RemoveEmptyEntries);
}

// Inventory Management. Also the staff form model.
[Index(nameof(Sku), IsUnique = true)]
public class Part
{
    public int PartId { get; set; }

    [Required, StringLength(80), Display(Name = "Part name")]
    public string Name { get; set; } = "";

    [Required, StringLength(40)]
    public string Category { get; set; } = "";

    [Required, StringLength(20), Display(Name = "SKU")]
    [RegularExpression(@"^[A-Za-z0-9-]{3,20}$", ErrorMessage = "Use 3 to 20 letters, digits or dashes.")]
    public string Sku { get; set; } = "";

    // Concurrency check: two staff logging the last unit at once cannot both succeed.
    [ConcurrencyCheck, Display(Name = "Quantity in stock")]
    [Range(0, 100000, ErrorMessage = "Enter a whole number from 0 to 100,000.")]
    public int QuantityInStock { get; set; }

    [Display(Name = "Low-stock threshold")]
    [Range(0, 10000, ErrorMessage = "Enter a whole number from 0 to 10,000.")]
    public int LowStockThreshold { get; set; }

    [Display(Name = "Unit price (RM)")]
    [Range(0.01, 100000, ErrorMessage = "Enter a price from RM 0.01 to RM 100,000.")]
    public decimal UnitPrice { get; set; }

    public bool IsLow => QuantityInStock <= LowStockThreshold;
}
