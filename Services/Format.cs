using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;

namespace CarServiceAndRepairManagement.Services;

// One place for how money, dates and labels look: RM with two decimals, dates as dd/mm/yyyy.
public static class Format
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public static string Rm(this decimal amount) => "RM " + amount.ToString("N2", Invariant);

    public static string Day(this DateTime date) => date.ToString("dd/MM/yyyy", Invariant);

    public static string Time(this DateTime date) => date.ToString("h:mm tt", Invariant);

    public static string Stamp(this DateTime date) => $"{date.Day()}, {date.Time()}";

    public static string Slot(this TimeSpan time) => DateTime.Today.Add(time).Time();

    public static bool TryParseDay(string? text, out DateTime date) =>
        DateTime.TryParseExact(text?.Trim(), "dd/MM/yyyy", Invariant, DateTimeStyles.None, out date);

    // The [Display(Name = ...)] of an enum value, or its name when it has none.
    public static string Label(this Enum value) =>
        value.GetType().GetField(value.ToString())?.GetCustomAttribute<DisplayAttribute>()?.Name ?? value.ToString();
}
