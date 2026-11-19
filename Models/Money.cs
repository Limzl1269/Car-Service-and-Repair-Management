using System.ComponentModel.DataAnnotations;

namespace CarServiceAndRepairManagement.Models;

public enum PaymentMethod
{
    Card,
    [Display(Name = "Online banking")] OnlineBanking,
    [Display(Name = "Pay at counter")] Counter,
}

public enum PaymentStatus { Paid, Pending }

public enum PaymentPurpose
{
    [Display(Name = "Service package")] ServicePackage,
    [Display(Name = "Diagnostic fee")] DiagnosticFee,
    [Display(Name = "Final balance")] FinalBalance,
}

public class Payment
{
    public int PaymentId { get; set; }
    public int AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;
    public PaymentPurpose Purpose { get; set; }

    // Amount charged after the points discount.
    public decimal Amount { get; set; }
    public int PointsRedeemed { get; set; }
    public decimal Discount { get; set; }
    public PaymentMethod Method { get; set; }

    // Card and online banking are paid at checkout. Counter payments stay Pending until staff takes the money.
    public PaymentStatus Status { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? PaidAt { get; set; }

    // A checkout: the bill minus the points discount, paid now unless the customer chose the counter.
    public static Payment For(PaymentPurpose purpose, decimal amountDue, int points, PaymentMethod method, decimal discount)
    {
        var paidNow = method != PaymentMethod.Counter;
        return new Payment
        {
            Purpose = purpose, Amount = amountDue - discount, PointsRedeemed = points, Discount = discount, Method = method,
            Status = paidNow ? PaymentStatus.Paid : PaymentStatus.Pending, PaidAt = paidNow ? DateTime.Now : null,
        };
    }
}

public enum LoyaltyType { Earned, Redeemed }

public class LoyaltyTransaction
{
    public int LoyaltyTransactionId { get; set; }
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public int? AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }
    public LoyaltyType Type { get; set; }

    // Positive when earned, negative when redeemed.
    public int Points { get; set; }
    [StringLength(200)] public string Description { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
