using System.Globalization;

namespace TollFeeCalculator.Tests.OriginalCalculator;

// Fees in the original fee table, in SEK.
internal static class Fees
{
    public const int None = 0;
    public const int Low = 8;
    public const int Medium = 13;
    public const int High = 18;
    public const int DailyMax = 60;
}

internal static class Dates
{
    // A normal Tuesday: not near a holiday and not in July.
    public static readonly DateOnly OrdinaryWeekday = new(2013, 2, 5);

    public static readonly DateOnly Saturday = new(2013, 2, 9);
    public static readonly DateOnly Sunday = new(2013, 2, 10);
}

internal static class OriginalTollFreeDates
{
    // Weekdays the original code treats as toll-free in 2013, apart from July.
    public static readonly DateOnly[] Weekdays2013 =
    [
        new(2013, 1, 1),
        new(2013, 3, 28),
        new(2013, 3, 29),
        new(2013, 4, 1),
        new(2013, 4, 30),
        new(2013, 5, 1),
        new(2013, 5, 8),
        new(2013, 5, 9),
        new(2013, 6, 5),
        new(2013, 6, 6),
        new(2013, 6, 21),
        new(2013, 11, 1),
        new(2013, 12, 24),
        new(2013, 12, 25),
        new(2013, 12, 26),
        new(2013, 12, 31),
    ];
}

internal static class Passes
{
    public static DateTime At(DateOnly date, string time) =>
        date.ToDateTime(TimeOnly.Parse(time, CultureInfo.InvariantCulture));

    public static DateTime[] On(DateOnly date, params string[] times) =>
        times.Select(time => At(date, time)).ToArray();
}

// For vehicle types that have no class in the original code.
internal sealed class TestVehicle(string vehicleType) : Vehicle
{
    public string GetVehicleType() => vehicleType;
}
