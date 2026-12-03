namespace TollFeeCalculator.Rules;

/// <summary>Swedish public holidays for any year.</summary>
internal static class SwedishPublicHolidays
{
    private const int DaysPerWeek = 7;
    private const int MidsummerEveOffset = -1;
    private const int GoodFridayOffset = -2;
    private const int EasterSundayOffset = 0;
    private const int EasterMondayOffset = 1;
    private const int AscensionDayOffset = 39;
    private const int WhitSundayOffset = 49;

    private static readonly (int Month, int Day) NewYearsDay = (1, 1);
    private static readonly (int Month, int Day) Epiphany = (1, 6);
    private static readonly (int Month, int Day) MayDay = (5, 1);
    private static readonly (int Month, int Day) NationalDay = (6, 6);
    private static readonly (int Month, int Day) ChristmasDay = (12, 25);
    private static readonly (int Month, int Day) BoxingDay = (12, 26);
    private static readonly (int Month, int Day) ChristmasEve = (12, 24);
    private static readonly (int Month, int Day) NewYearsEve = (12, 31);

    // Midsummer Day and All Saints' Day are the first Saturday on or after these dates.
    private static readonly (int Month, int Day) EarliestMidsummerDay = (6, 20);
    private static readonly (int Month, int Day) EarliestAllSaintsDay = (10, 31);

    /// <summary>Whether the date is an official public holiday.</summary>
    public static bool IsPublicHoliday(DateOnly date)
    {
        if (IsOn(date, NewYearsDay) || IsOn(date, Epiphany) || IsOn(date, MayDay)
            || IsOn(date, NationalDay) || IsOn(date, ChristmasDay) || IsOn(date, BoxingDay))
        {
            return true;
        }

        if (date == MidsummerDay(date.Year) || date == AllSaintsDay(date.Year))
        {
            return true;
        }

        var daysAfterEaster = date.DayNumber - EasterSunday(date.Year).DayNumber;
        return daysAfterEaster is GoodFridayOffset or EasterSundayOffset or EasterMondayOffset
            or AscensionDayOffset or WhitSundayOffset;
    }

    /// <summary>Midsummer Eve, Christmas Eve and New Year's Eve. Not official holidays, but days off.</summary>
    public static bool IsHolidayEve(DateOnly date) =>
        IsOn(date, ChristmasEve)
        || IsOn(date, NewYearsEve)
        || date == MidsummerDay(date.Year).AddDays(MidsummerEveOffset);

    /// <summary>Easter Sunday, using the anonymous Gregorian algorithm. The numbers come from the formula.</summary>
    public static DateOnly EasterSunday(int year)
    {
        var a = year % 19;
        var b = year / 100;
        var c = year % 100;
        var d = b / 4;
        var e = b % 4;
        var f = (b + 8) / 25;
        var g = (b - f + 1) / 3;
        var h = ((19 * a) + b - d - g + 15) % 30;
        var i = c / 4;
        var k = c % 4;
        var l = (32 + (2 * e) + (2 * i) - h - k) % 7;
        var m = (a + (11 * h) + (22 * l)) / 451;
        var month = (h + l - (7 * m) + 114) / 31;
        var day = ((h + l - (7 * m) + 114) % 31) + 1;

        return new DateOnly(year, month, day);
    }

    private static DateOnly MidsummerDay(int year) => SaturdayOnOrAfter(On(year, EarliestMidsummerDay));

    private static DateOnly AllSaintsDay(int year) => SaturdayOnOrAfter(On(year, EarliestAllSaintsDay));

    private static DateOnly SaturdayOnOrAfter(DateOnly date)
    {
        var daysUntilSaturday = ((int)DayOfWeek.Saturday - (int)date.DayOfWeek + DaysPerWeek) % DaysPerWeek;
        return date.AddDays(daysUntilSaturday);
    }

    private static DateOnly On(int year, (int Month, int Day) date) => new(year, date.Month, date.Day);

    private static bool IsOn(DateOnly date, (int Month, int Day) day) => date.Month == day.Month && date.Day == day.Day;
}
