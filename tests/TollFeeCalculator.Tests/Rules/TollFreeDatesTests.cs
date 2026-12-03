using TollFeeCalculator.Configuration;
using TollFeeCalculator.Rules;
using TollFeeCalculator.Tests.Configuration;

namespace TollFeeCalculator.Tests.Rules;

public sealed class TollFreeDatesTests
{
    private const int Year2013 = 2013;

    // Weekdays the original code treats as toll-free in 2013, apart from July.
    private static readonly DateOnly[] OriginalTollFreeWeekdays2013 =
    [
        new(2013, 1, 1), new(2013, 3, 28), new(2013, 3, 29), new(2013, 4, 1),
        new(2013, 4, 30), new(2013, 5, 1), new(2013, 5, 8), new(2013, 5, 9),
        new(2013, 6, 5), new(2013, 6, 6), new(2013, 6, 21), new(2013, 11, 1),
        new(2013, 12, 24), new(2013, 12, 25), new(2013, 12, 26), new(2013, 12, 31),
    ];
    private static readonly TollFreeDateOptions DefaultRules = ValidOptions.Create().TollFreeDates;

    private readonly TollFreeDates _dates = new(DefaultRules);

    [Fact]
    public void ReasonFor_DefaultRulesForEveryDayOf2013_MatchesOriginalCode()
    {
        var day = new DateOnly(Year2013, 1, 1);
        var firstDayOfNextYear = new DateOnly(Year2013 + 1, 1, 1);

        for (; day < firstDayOfNextYear; day = day.AddDays(1))
        {
            var originallyFree = day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday
                || day.Month == ValidOptions.July
                || OriginalTollFreeWeekdays2013.Contains(day);

            Assert.True(originallyFree == (_dates.ReasonFor(day) is not null), $"{day:yyyy-MM-dd}");
        }
    }

    // 2026 dates, checked against a calendar.
    public static TheoryData<DateOnly, TollFreeReason?> Dates2026 => new()
    {
        { new(2026, 1, 5), TollFreeReason.DayBeforePublicHoliday },
        { new(2026, 1, 6), TollFreeReason.PublicHoliday },
        { new(2026, 1, 7), null },
        { new(2026, 3, 7), TollFreeReason.Weekend },
        { new(2026, 4, 2), TollFreeReason.DayBeforePublicHoliday },
        { new(2026, 6, 5), TollFreeReason.DayBeforePublicHoliday },
        { new(2026, 6, 18), null },
        { new(2026, 6, 19), TollFreeReason.HolidayEve },
        { new(2026, 7, 4), TollFreeReason.Weekend },
        { new(2026, 7, 15), TollFreeReason.TollFreeMonth },
        { new(2026, 10, 30), TollFreeReason.DayBeforePublicHoliday },
        { new(2026, 12, 23), null },
        { new(2026, 12, 24), TollFreeReason.HolidayEve },
    };

    [Theory]
    [MemberData(nameof(Dates2026))]
    public void ReasonFor_DateIn2026_ReturnsExpectedReason(DateOnly date, TollFreeReason? expected)
    {
        Assert.Equal(expected, _dates.ReasonFor(date));
    }

    [Theory]
    [MemberData(nameof(Dates2026))]
    public void ReasonFor_DayBeforeRuleOff_OnlyDayBeforeDatesAreCharged(DateOnly date, TollFreeReason? defaultReason)
    {
        var dates = new TollFreeDates(DefaultRules with { DayBeforePublicHoliday = false });

        var expected = defaultReason == TollFreeReason.DayBeforePublicHoliday ? null : defaultReason;
        Assert.Equal(expected, dates.ReasonFor(date));
    }

    [Fact]
    public void ReasonFor_NoTollFreeMonths_JulyWeekdayIsCharged()
    {
        var dates = new TollFreeDates(DefaultRules with { TollFreeMonths = [] });

        Assert.Null(dates.ReasonFor(new DateOnly(2026, 7, 15)));
    }

    [Fact]
    public void ReasonFor_AdditionalDate_IsFree()
    {
        var ordinaryWeekday = new DateOnly(2026, 2, 4);
        var dates = new TollFreeDates(DefaultRules with { AdditionalDates = [ordinaryWeekday] });

        Assert.Equal(TollFreeReason.AdditionalDate, dates.ReasonFor(ordinaryWeekday));
    }
}
