using System.ComponentModel.DataAnnotations;

namespace CarServiceAndRepairManagement.Models;

// ---- Accounts (customers and staff) ----

public class ContactViewModel
{
    [Required, Display(Name = "Full name")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Full name must be 2 to 100 characters.")]
    public string FullName { get; set; } = "";

    [Required, EmailAddress(ErrorMessage = "Enter a valid email address."), StringLength(150)]
    public string Email { get; set; } = "";

    [Required, Display(Name = "Phone number")]
    [RegularExpression(@"^\+?[0-9][0-9\s-]{7,14}$", ErrorMessage = "Enter a valid phone number, for example 012-345 6789.")]
    public string PhoneNumber { get; set; } = "";
}

public class RegisterViewModel : ContactViewModel
{
    [Required, DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Use at least 8 characters.")]
    public string Password { get; set; } = "";

    [Required, DataType(DataType.Password), Display(Name = "Confirm password")]
    [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
    public string ConfirmPassword { get; set; } = "";
}

public class LoginViewModel
{
    [Required, EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = "";

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = "";
}

public class ProfileViewModel : ContactViewModel
{
    [Display(Name = "Profile picture")]
    public IFormFile? Picture { get; set; }

    // Display only
    public string? ProfileImagePath { get; set; }
}

// ---- Garage ----

public class VehicleViewModel
{
    [Required(ErrorMessage = "Choose a brand.")]
    public string? Brand { get; set; }

    [Required(ErrorMessage = "Choose a model."), Display(Name = "Model")]
    public int? CarModelId { get; set; }

    [Required, Display(Name = "Plate number")]
    [RegularExpression(@"^\s*[A-Za-z]{1,4}\s*[0-9]{1,4}\s*[A-Za-z]?\s*$", ErrorMessage = "Enter a Malaysian plate, for example WXY 1234.")]
    public string PlateNumber { get; set; } = "";

    [Required, Display(Name = "Manufacturing year")]
    public int? Year { get; set; }

    [Required, StringLength(30)]
    public string Color { get; set; } = "";
}

// ---- Booking ----

// A day and a slot: moving a booking needs only these.
public class SlotViewModel
{
    [Required(ErrorMessage = "Pick a date.")]
    [RegularExpression(@"^\d{2}/\d{2}/\d{4}$", ErrorMessage = "Enter the date as dd/mm/yyyy.")]
    public string? Date { get; set; }

    [Required(ErrorMessage = "Pick a time slot."), Display(Name = "Time slot")]
    public string? Slot { get; set; }
}

public class ScheduleViewModel : SlotViewModel
{
    [Required(ErrorMessage = "Choose one of your vehicles."), Display(Name = "Vehicle")]
    public int? VehicleId { get; set; }

    [Required(ErrorMessage = "Choose how you will pay."), Display(Name = "Payment method")]
    public PaymentMethod? PaymentMethod { get; set; }
}

public class ServiceBookingViewModel : ScheduleViewModel
{
    [Required(ErrorMessage = "Choose a service package."), Display(Name = "Service package")]
    public int? ServicePackageId { get; set; }

    [Display(Name = "Loyalty points to use")]
    public int PointsToRedeem { get; set; }
}

public class RepairBookingViewModel : ScheduleViewModel
{
    [Display(Name = "Area of the car")]
    public string? IssueCategory { get; set; }

    [Required(ErrorMessage = "Tell us what is wrong."), Display(Name = "What is wrong")]
    [StringLength(1000, MinimumLength = 20, ErrorMessage = "Give us at least 20 characters: what happens, when, and any warning lights.")]
    public string IssueDescription { get; set; } = "";
}

public class SettleViewModel
{
    [Display(Name = "Loyalty points to use")]
    public int PointsToRedeem { get; set; }

    [Required(ErrorMessage = "Choose how you will pay."), Display(Name = "Payment method")]
    public PaymentMethod? PaymentMethod { get; set; }
}

public class InvoiceViewModel
{
    // Repairs only; checked in the controller because service appointments use the same form for notes.
    [Display(Name = "Labour cost (RM)")]
    [Range(0, 100000, ErrorMessage = "Enter an amount from RM 0 to RM 100,000.")]
    public decimal? LaborCost { get; set; }

    [StringLength(1000), Display(Name = "Mechanic notes")]
    public string? MechanicNotes { get; set; }
}

// ---- Dashboards ----

public record CustomerDashboardViewModel(
    Customer Customer, List<Appointment> Active, List<Appointment> History, List<LoyaltyTransaction> Loyalty, int VehicleCount);

public record StaffDashboardViewModel(
    List<Appointment> Today, List<Appointment> Active, List<Part> LowStock, List<AppointmentLog> Activity, int AwaitingPayment);
