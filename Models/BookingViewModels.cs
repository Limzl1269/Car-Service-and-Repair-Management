using System.ComponentModel.DataAnnotations;

namespace ElectronicRepairSystem.Models;

// Step 1 of booking: what to fix and when.
public class BookingViewModel
{
    public const int OpeningHour = 10, ClosingHour = 18; // hourly slots, last one starts at 6 PM

    [Required(ErrorMessage = "Please select your device model."), Display(Name = "Device model")]
    public int? DeviceModelId { get; set; }

    public bool IsDiagnosticOnly { get; set; }

    public List<int> PartIds { get; set; } = [];

    [Required(ErrorMessage = "Please pick a date."), DataType(DataType.Date)]
    public DateTime? Date { get; set; }

    [Required(ErrorMessage = "Please pick a time."), Display(Name = "Time")]
    [Range(OpeningHour, ClosingHour, ErrorMessage = "Please pick one of the listed times.")]
    public int? Hour { get; set; }

    [StringLength(500), Display(Name = "Describe the issue (optional)")]
    public string? IssueDescription { get; set; }
}

// Step 2 of booking: contact details and payment.
public class CheckoutViewModel : ContactViewModel
{
    [Required(ErrorMessage = "Please choose a payment method."), Display(Name = "Payment method")]
    public PaymentMethod? PaymentMethod { get; set; }

    // Card details are validated and then discarded: this demo never stores or charges a card.
    [Display(Name = "Card number")] public string? CardNumber { get; set; }
    [Display(Name = "Expiry (MM/YY)")] public string? CardExpiry { get; set; }
    [Display(Name = "Security code")] public string? CardCvv { get; set; }
}

public record DashboardViewModel(List<Appointment> Appointments, List<RepairLog> Logs, List<SparePart> LowStock);
