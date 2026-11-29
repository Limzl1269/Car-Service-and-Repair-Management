namespace CarServiceAndRepairManagement.Models;

// Workshop facts shown on the website and used by the booking rules, kept in one place.
public static class Workshop
{
    public const string Name = "Toyoto Autocare Centre";
    public const string Brand = "Toyoto";
    public const string Phone = "+60 88-555 186";
    public const string Email = "service@toyotoautocare.example";
    // Fictional contact details: street and district only, a phone that is not a real line, a .example mailbox.
    public const string AddressLine1 = "Jalan Bengkel Utama, Kolombong";
    public const string AddressLine2 = "Kota Kinabalu, Sabah";
    public const string Hours = "Monday to Saturday, 8:30 AM to 6:00 PM";
    public const string ClosedDays = "Closed on Sundays and public holidays";

    public const decimal DiagnosticFee = 50m;

    // Three service bays, so at most three cars can be booked into the same slot.
    public const int BaysPerSlot = 3;
    public const int BookingWindowDays = 60;

    public static readonly TimeSpan[] Slots =
        [new(9, 0, 0), new(10, 0, 0), new(11, 0, 0), new(12, 0, 0), new(14, 0, 0), new(15, 0, 0), new(16, 0, 0), new(17, 0, 0)];

    // A job must be finished by closing time. A repair books the inspection, so it needs an hour.
    public static readonly TimeSpan ClosingTime = new(18, 0, 0);
    public const int InspectionMinutes = 60;
    public static bool Fits(TimeSpan start, int minutes) => start + TimeSpan.FromMinutes(minutes) <= ClosingTime;

    // Runs at startup (debug builds), like LoyaltyService.SelfCheck.
    public static void SelfCheck()
    {
        System.Diagnostics.Debug.Assert(Fits(new(14, 0, 0), 240) && !Fits(new(15, 0, 0), 240) && Fits(new(17, 0, 0), InspectionMinutes));
        var job = new Appointment();             // no stage history yet
        job.MoveTo(AppointmentStatus.CheckedIn);
        job.MoveTo(AppointmentStatus.InProgress); // skips Diagnosing and Waiting for parts
        System.Diagnostics.Debug.Assert(job.HasReached(AppointmentStatus.Booked) && job.HasReached(AppointmentStatus.CheckedIn)
            && !job.HasReached(AppointmentStatus.Diagnosing) && job.HasReached(AppointmentStatus.InProgress)
            && !job.HasReached(AppointmentStatus.Completed));
    }

    public static bool IsOpenOn(DateTime day) => day.DayOfWeek != DayOfWeek.Sunday;

    public static readonly string[] IssueCategories = ["Engine", "Brakes", "Suspension", "Electrical", "Air conditioning", "Other"];

    public static readonly string[] PartCategories =
        ["Engine oil", "Filters", "Brakes", "Ignition", "Fluids", "Electrical", "Wipers", "Belts", "Wheels and tyres", "Air conditioning"];

    public static readonly string[] BodyTypes =
        ["Compact Sedan", "Sedan", "Executive Sedan", "Hatchback", "Compact SUV", "7-Seater SUV", "MPV", "Luxury MPV", "Pickup Truck", "Sports Coupe"];
}
