using System.Collections.Frozen;
using Tolling.Helpers;

namespace Tolling.Rules;

internal static class TollFreeDates
{
    private static readonly FrozenSet<DayOfWeek> _weekends = [DayOfWeek.Saturday, DayOfWeek.Sunday];

    private static bool IsWeekend(DateOnly date) => _weekends.Contains(date.DayOfWeek);
    private static bool IsDayBeforeHoliday(DateOnly date) => SwedishHolidays.IsHoliday(date.AddDays(1));
    private static bool IsJuly(DateOnly date) => date.Month == 7;

    public static bool IsTollFree(DateOnly date)
    {
        return IsWeekend(date)
            || SwedishHolidays.IsHoliday(date)
            || IsDayBeforeHoliday(date)
            || IsJuly(date);
    }
}
