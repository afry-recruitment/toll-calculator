namespace Tolling.Helpers;

/// <summary>
/// Handles Swedish public holidays.
/// </summary>
internal static class SwedishHolidays
{
    private static readonly Func<int, DateOnly> _nyarsdagen = year => new(year, 1, 1);
    private static readonly Func<int, DateOnly> _trettondedagJul = year => new(year, 1, 6);
    private static readonly Func<int, DateOnly> _langfredagen = year => GetEasterSunday(year).AddDays(-2);
    private static readonly Func<int, DateOnly> _paskdagen = year => GetEasterSunday(year);
    private static readonly Func<int, DateOnly> _annandagPask = year => GetEasterSunday(year).AddDays(1);
    private static readonly Func<int, DateOnly> _forstaMaj = year => new(year, 5, 1);
    private static readonly Func<int, DateOnly> _kristiHimmelsfardsdag = year => GetEasterSunday(year).AddDays(39);
    private static readonly Func<int, DateOnly> _pingstdagen = year => GetEasterSunday(year).AddDays(49);
    private static readonly Func<int, DateOnly> _nationaldagen = year => new(year, 6, 6);
    private static readonly Func<int, DateOnly> _midsommardagen = year => FirstSaturdayFrom(new(year, 6, 20));
    private static readonly Func<int, DateOnly> _allaHelgonsDag = year => FirstSaturdayFrom(new(year, 10, 31));
    private static readonly Func<int, DateOnly> _juldagen = year => new(year, 12, 25);
    private static readonly Func<int, DateOnly> _annandagJul = year => new(year, 12, 26);

    private static readonly Func<int, DateOnly>[] _holidays =
    [
        _nyarsdagen, _trettondedagJul, _langfredagen, _paskdagen, _annandagPask, _forstaMaj, _kristiHimmelsfardsdag,
        _pingstdagen, _nationaldagen, _midsommardagen, _allaHelgonsDag, _juldagen, _annandagJul
    ];

    public static bool IsHoliday(DateOnly date) => _holidays.Any(holiday => holiday(date.Year) == date);

    private static DateOnly FirstSaturdayFrom(DateOnly date)
    {
        while (date.DayOfWeek != DayOfWeek.Saturday)
        {
            date = date.AddDays(1);
        }

        return date;
    }

    // Anonymous Gregorian algorithm
    private static DateOnly GetEasterSunday(int year)
    {
        int metonicYear = year % 19;
        (int century, int yearInCentury) = Math.DivRem(year, 100);
        (int centuryLeap, int centuryRem) = Math.DivRem(century, 4);
        (int yearLeap, int yearRem) = Math.DivRem(yearInCentury, 4);

        int lunarCorrection = (century - (century + 8) / 25 + 1) / 3;

        int daysToFullMoon = (19 * metonicYear + century - centuryLeap - lunarCorrection + 15) % 30;
        int daysToSunday = (32 + 2 * centuryRem + 2 * yearLeap - daysToFullMoon - yearRem) % 7;
        int correction = (metonicYear + 11 * daysToFullMoon + 22 * daysToSunday) / 451;

        int encodedDate = daysToFullMoon + daysToSunday - 7 * correction + 114;
        (int month, int dayZeroBased) = Math.DivRem(encodedDate, 31);

        return new DateOnly(year, month, dayZeroBased + 1);
    }
}
