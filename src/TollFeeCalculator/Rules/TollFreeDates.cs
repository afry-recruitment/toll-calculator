using System.Collections.Frozen;
using TollFeeCalculator.Configuration;

namespace TollFeeCalculator.Rules;

/// <summary>Decides if a date is toll-free, and why.</summary>
internal sealed class TollFreeDates
{
    private readonly bool _dayBeforePublicHolidayIsFree;
    private readonly FrozenSet<int> _tollFreeMonths;
    private readonly FrozenSet<DateOnly> _additionalDates;

    /// <param name="options">Rules that have passed validation.</param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
    public TollFreeDates(TollFreeDateOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _dayBeforePublicHolidayIsFree = options.DayBeforePublicHoliday;
        _tollFreeMonths = options.TollFreeMonths.ToFrozenSet();
        _additionalDates = options.AdditionalDates.ToFrozenSet();
    }

    /// <summary>Why the date is free, or null. Weekends and holidays are checked first.</summary>
    public TollFreeReason? ReasonFor(DateOnly date)
    {
        if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            return TollFreeReason.Weekend;
        }

        if (SwedishPublicHolidays.IsPublicHoliday(date))
        {
            return TollFreeReason.PublicHoliday;
        }

        if (SwedishPublicHolidays.IsHolidayEve(date))
        {
            return TollFreeReason.HolidayEve;
        }

        // Only official holidays, not the eves. Matches the original 2013 list.
        if (_dayBeforePublicHolidayIsFree && date < DateOnly.MaxValue
            && SwedishPublicHolidays.IsPublicHoliday(date.AddDays(1)))
        {
            return TollFreeReason.DayBeforePublicHoliday;
        }

        if (_tollFreeMonths.Contains(date.Month))
        {
            return TollFreeReason.TollFreeMonth;
        }

        if (_additionalDates.Contains(date))
        {
            return TollFreeReason.AdditionalDate;
        }

        return null;
    }
}
