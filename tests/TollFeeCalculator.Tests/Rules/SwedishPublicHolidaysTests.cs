using TollFeeCalculator.Rules;

namespace TollFeeCalculator.Tests.Rules;

public sealed class SwedishPublicHolidaysTests
{
    [Theory]
    [InlineData(2013, 3, 31)]
    [InlineData(2025, 4, 20)]
    [InlineData(2026, 4, 5)]
    [InlineData(2285, 3, 22)] // earliest possible date
    [InlineData(2038, 4, 25)] // latest possible date
    public void EasterSunday_KnownYear_ReturnsPublishedDate(int year, int month, int day)
    {
        Assert.Equal(new DateOnly(year, month, day), SwedishPublicHolidays.EasterSunday(year));
    }

    [Fact]
    public void IsPublicHoliday_EveryDayOf2025_MatchesOfficialHolidays()
    {
        DateOnly[] expected =
        [
            new(2025, 1, 1), new(2025, 1, 6), new(2025, 4, 18), new(2025, 4, 20), new(2025, 4, 21),
            new(2025, 5, 1), new(2025, 5, 29), new(2025, 6, 6), new(2025, 6, 8), new(2025, 6, 21),
            new(2025, 11, 1), new(2025, 12, 25), new(2025, 12, 26),
        ];

        Assert.Equal(expected, DaysIn(2025).Where(SwedishPublicHolidays.IsPublicHoliday));
    }

    [Fact]
    public void IsPublicHoliday_EveryDayOf2026_MatchesOfficialHolidays()
    {
        DateOnly[] expected =
        [
            new(2026, 1, 1), new(2026, 1, 6), new(2026, 4, 3), new(2026, 4, 5), new(2026, 4, 6),
            new(2026, 5, 1), new(2026, 5, 14), new(2026, 5, 24), new(2026, 6, 6), new(2026, 6, 20),
            new(2026, 10, 31), new(2026, 12, 25), new(2026, 12, 26),
        ];

        Assert.Equal(expected, DaysIn(2026).Where(SwedishPublicHolidays.IsPublicHoliday));
    }

    [Theory]
    [InlineData(2025, 6, 20)]
    [InlineData(2026, 6, 19)]
    public void IsHolidayEve_EveryDayOfYear_MatchesMidsummerChristmasAndNewYearsEve(
        int year, int midsummerMonth, int midsummerDay)
    {
        DateOnly[] expected =
        [
            new(year, midsummerMonth, midsummerDay),
            new(year, 12, 24),
            new(year, 12, 31),
        ];

        Assert.Equal(expected, DaysIn(year).Where(SwedishPublicHolidays.IsHolidayEve));
    }

    private static IEnumerable<DateOnly> DaysIn(int year)
    {
        for (var day = new DateOnly(year, 1, 1); day.Year == year; day = day.AddDays(1))
        {
            yield return day;
        }
    }
}
