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
