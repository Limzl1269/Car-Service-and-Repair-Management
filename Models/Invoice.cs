using System.ComponentModel.DataAnnotations;

namespace ElectronicRepairSystem.Models;

public enum PaymentMethod { Card, Counter }
public enum PaymentStatus { Unpaid, Paid }

public class Invoice
{
    public const decimal TaxRate = 0.08m; // Malaysian service tax (SST)

    public int InvoiceId { get; set; }
    public int AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;

    // Contact details typed at checkout (may differ from the account profile).
    [StringLength(100)] public string BillingName { get; set; } = "";
    [StringLength(20)] public string BillingPhone { get; set; } = "";
    [StringLength(150)] public string BillingEmail { get; set; } = "";

    public decimal SubTotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
    public DateTime? PaymentDate { get; set; }
    public DateTime IssuedAt { get; set; } = DateTime.Now;

    public string Number => $"INV-{InvoiceId:D5}";

    public static (decimal SubTotal, decimal Tax, decimal Total) Totals(IEnumerable<decimal> prices)
    {
        var subTotal = prices.Sum();
        var tax = Math.Round(subTotal * TaxRate, 2, MidpointRounding.AwayFromZero);
        return (subTotal, tax, subTotal + tax);
    }
}
