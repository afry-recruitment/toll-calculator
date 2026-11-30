using Tolling.Helpers;

namespace Tolling.Tests;

public class SwedishHolidaysTests
{
    private static readonly DateOnly[] _holidays2013 =
    [
        new(2013, 1, 1),
        new(2013, 1, 6),
        new(2013, 3, 29),
        new(2013, 3, 31),
        new(2013, 4, 1),
        new(2013, 5, 1),
        new(2013, 5, 9),
        new(2013, 5, 19),
        new(2013, 6, 6),
        new(2013, 6, 22),
        new(2013, 11, 2),
        new(2013, 12, 25),
        new(2013, 12, 26),
    ];

    [Fact]
    public void Year2013_HolidaysMatchTheExpectedDates()
    {
        DateOnly firstDay = new(2013, 1, 1);

        IEnumerable<DateOnly> holidays = Enumerable.Range(0, 365)
            .Select(firstDay.AddDays)
            .Where(SwedishHolidays.IsHoliday);

        Assert.Equal(_holidays2013, holidays);
    }

    [Theory]
    [InlineData(2008, 3, 23)]
    [InlineData(2013, 3, 31)]
    [InlineData(2024, 3, 31)]
    [InlineData(2025, 4, 20)]
    [InlineData(2026, 4, 5)]
    [InlineData(2027, 3, 28)]
    [InlineData(2038, 4, 25)]
    public void Paskdagen_IsHoliday(int year, int month, int day)
    {
        Assert.True(SwedishHolidays.IsHoliday(new DateOnly(year, month, day)));
    }

    [Theory]
    [InlineData(2024, 6, 22)]
    [InlineData(2025, 6, 21)]
    [InlineData(2026, 6, 20)]
    public void Midsommardagen_IsHoliday(int year, int month, int day)
    {
        Assert.True(SwedishHolidays.IsHoliday(new DateOnly(year, month, day)));
    }

    [Theory]
    [InlineData(2024, 11, 2)]
    [InlineData(2025, 11, 1)]
    [InlineData(2026, 10, 31)]
    public void AllaHelgonsDag_IsHoliday(int year, int month, int day)
    {
        Assert.True(SwedishHolidays.IsHoliday(new DateOnly(year, month, day)));
    }
}
