namespace CarServiceAndRepairManagement.Models;

// Workshop facts shown on the website and used by the booking rules, kept in one place.
public static class Workshop
{
    public const string Name = "Toyoto Autocare Centre";
    public const string Brand = "Toyoto";
    public const string Phone = "+60 3-5555 0186";
    public const string Email = "service@toyotoautocare.local";
    public const string AddressLine1 = "Lot 7, Jalan Bengkel Utama 3";
    public const string AddressLine2 = "Taman Perindustrian Segambut, 51200 Kuala Lumpur";
    public const string Hours = "Monday to Saturday, 8:30 AM to 6:00 PM";
    public const string ClosedDays = "Closed on Sundays and public holidays";

    public const decimal DiagnosticFee = 50m;

    // Three service bays, so at most three cars can be booked into the same slot.
    public const int BaysPerSlot = 3;
    public const int BookingWindowDays = 60;

    public static readonly TimeSpan[] Slots =
        [new(9, 0, 0), new(10, 0, 0), new(11, 0, 0), new(12, 0, 0), new(14, 0, 0), new(15, 0, 0), new(16, 0, 0), new(17, 0, 0)];

    public static bool IsOpenOn(DateTime day) => day.DayOfWeek != DayOfWeek.Sunday;

    public static readonly string[] IssueCategories = ["Engine", "Brakes", "Suspension", "Electrical", "Air conditioning", "Other"];

    public static readonly string[] PartCategories =
        ["Engine oil", "Filters", "Brakes", "Ignition", "Fluids", "Electrical", "Wipers", "Belts", "Wheels and tyres", "Air conditioning"];

    public static readonly string[] BodyTypes =
        ["Compact Sedan", "Sedan", "Executive Sedan", "Hatchback", "Compact SUV", "7-Seater SUV", "MPV", "Luxury MPV", "Pickup Truck", "Sports Coupe"];
}
