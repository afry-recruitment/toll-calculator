using System;
using System.Globalization;
using PublicHoliday;
using TollFeeCalculator;

public class TollCalculator
{
    private const int MaxDailyFee = 60;
    private static readonly TimeSpan FeeWindow = TimeSpan.FromHours(1);

    /**
     * Calculate the total toll fee for one day
     *
     * @param vehicle - the vehicle
     * @param dates   - date and time of all passes on one day
     * @return - the total toll fee for that day
     */

    public int GetTollFee(Vehicle vehicle, DateTime[] dates)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        ArgumentNullException.ThrowIfNull(dates);

        if (dates.Length == 0) return 0;
        if (!AllSameDay(dates))
            throw new ArgumentException("All passes must be on the same day.", nameof(dates));

        // Free passes (e.g. 18:30-06:00) are skipped so they never start an hour window.
        var passes = dates.OrderBy(d => d).Where(d => GetTollFee(d, vehicle) > 0).ToArray();
        if (passes.Length == 0) return 0;

        DateTime windowStart = passes[0];
        int highestFeeInWindow = 0;
        int totalFee = 0;

        foreach (DateTime pass in passes)
        {
            bool isOutsideWindow = pass - windowStart > FeeWindow;
            if (isOutsideWindow)
            {
                totalFee += highestFeeInWindow;
                windowStart = pass;
                highestFeeInWindow = 0;
            }

            highestFeeInWindow = Math.Max(highestFeeInWindow, GetTollFee(pass, vehicle));
        }
        totalFee += highestFeeInWindow;

        return Math.Min(totalFee, MaxDailyFee);
    }

    private static bool AllSameDay(DateTime[] dates) => dates.All(d => d.Date == dates[0].Date);

    private bool IsTollFreeVehicle(Vehicle vehicle) => Enum.GetNames<TollFreeVehicles>().Contains(vehicle.GetVehicleType(), StringComparer.OrdinalIgnoreCase);

    public int GetTollFee(DateTime date, Vehicle vehicle)
    {
        ArgumentNullException.ThrowIfNull(vehicle);

        if (IsTollFreeDate(date) || IsTollFreeVehicle(vehicle)) return 0;

        var time = TimeOnly.FromDateTime(date);
        int fee = 0;
        foreach (var period in FeeSchedule.Periods)
        {
            if (period.From > time) break;
            fee = period.Fee;
        }
        return fee;
    }

    private static readonly SwedenPublicHoliday SwedishHolidays = new();

    private bool IsTollFreeDate(DateTime date)
    {
        if (date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday) return true;
        if (date.Month == 7) return true;
        if (SwedishHolidays.IsPublicHoliday(date)) return true;
        // Day before a public holiday is free. The library also counts the eves (Christmas, Midsummer,
        // New Year's) as holidays, but the day before an eve is not free.
        var tomorrow = date.Date.AddDays(1);
        bool tomorrowIsEve = tomorrow == SwedenPublicHoliday.ChristmasEve(tomorrow.Year)
                          || tomorrow == SwedenPublicHoliday.MidsummerEve(tomorrow.Year)
                          || tomorrow == SwedenPublicHoliday.NewYearsEve(tomorrow.Year);
        if (SwedishHolidays.IsPublicHoliday(tomorrow) && !tomorrowIsEve) return true;

        return false;
    }
}