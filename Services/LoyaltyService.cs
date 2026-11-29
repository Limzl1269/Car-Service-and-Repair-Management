using System.Diagnostics;
using CarServiceAndRepairManagement.Models;

namespace CarServiceAndRepairManagement.Services;

// Workshop Loyalty and Rewards: earn 1 point per RM 1 paid, redeem 100 points for RM 10 off.
public static class LoyaltyService
{
    public const int PointsPerBlock = 100;
    public const decimal RinggitPerBlock = 10m;

    public static decimal DiscountFor(int points) => points / PointsPerBlock * RinggitPerBlock;

    // Whole blocks only, never more than the customer holds and never more than the bill.
    public static int MaxRedeemable(int balance, decimal amountDue) =>
        Math.Min(balance / PointsPerBlock, (int)(amountDue / RinggitPerBlock)) * PointsPerBlock;

    // An error message, or null when the points can be used on this bill.
    public static string? CheckRedemption(int points, int balance, decimal amountDue) =>
        points < 0 || points % PointsPerBlock != 0 ? $"Use points in steps of {PointsPerBlock}."
        : points > MaxRedeemable(balance, amountDue) ? "You cannot use that many points on this bill."
        : null;

    public static void Redeem(Customer customer, Appointment appointment, int points)
    {
        if (points == 0) return;
        customer.LoyaltyPoints -= points;
        customer.LoyaltyTransactions.Add(new LoyaltyTransaction
        {
            Appointment = appointment, Type = LoyaltyType.Redeemed, Points = -points,
            Description = $"Used on {appointment.ReferenceCode}",
        });
    }

    // Gives back the points used on a booking that was cancelled.
    public static void Return(Customer customer, Appointment appointment, int points)
    {
        if (points == 0) return;
        customer.LoyaltyPoints += points;
        customer.LoyaltyTransactions.Add(new LoyaltyTransaction
        {
            Appointment = appointment, Type = LoyaltyType.Returned, Points = points,
            Description = $"Returned from cancelled {appointment.ReferenceCode}",
        });
    }

    // Called once, when an appointment is completed. Only money actually paid earns points, not the points discount.
    public static int AwardForCompletion(Customer customer, Appointment appointment)
    {
        var points = (int)Math.Floor(appointment.Payments.Where(p => p.Status == PaymentStatus.Paid).Sum(p => p.Amount));
        if (points <= 0) return 0;
        customer.LoyaltyPoints += points;
        customer.LoyaltyTransactions.Add(new LoyaltyTransaction
        {
            Appointment = appointment, Type = LoyaltyType.Earned, Points = points,
            Description = $"Earned on {appointment.ReferenceCode}",
        });
        return points;
    }

    // Runs at startup (debug builds) so a broken rule shows up immediately.
    public static void SelfCheck()
    {
        Debug.Assert(DiscountFor(250) == 20m);
        Debug.Assert(MaxRedeemable(250, 220m) == 200);
        Debug.Assert(MaxRedeemable(900, 50m) == 500);
        Debug.Assert(MaxRedeemable(250, 9m) == 0);
        Debug.Assert(CheckRedemption(150, 250, 220m) != null);
        Debug.Assert(CheckRedemption(200, 250, 220m) == null);
    }
}
