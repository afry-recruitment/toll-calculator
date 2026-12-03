namespace TollFeeCalculator.Tests.OriginalCalculator;

// Required behaviour that the original code gets wrong. These tests fail on purpose.
public sealed class TollCalculatorKnownBugTests
{
    private readonly TollCalculator _calculator = new();
    private readonly Vehicle _car = new Car();

    // Bug: uses the Millisecond part (0-999) instead of the time between passes.
    [Fact]
    public void GetTollFee_PassesMoreThanAnHourApart_ChargesEachPass()
    {
        var fee = _calculator.GetTollFee(_car, Passes.On(Dates.OrdinaryWeekday, "06:15", "15:45"));

        Assert.Equal(Fees.Low + Fees.High, fee);
    }

    // Bug: intervalStart is never updated, so 08:15 isn't grouped with 07:30.
    [Fact]
    public void GetTollFee_PassAfterFirstWindowEnds_OpensNewWindowFromThatPass()
    {
        var fee = _calculator.GetTollFee(_car, Passes.On(Dates.OrdinaryWeekday, "06:00", "07:30", "08:15"));

        Assert.Equal(Fees.Low + Fees.High, fee);
    }

    // Bug: subtracts the first pass's fee instead of what was already charged.
    [Fact]
    public void GetTollFee_ThreePassesWithinHour_ChargesHighestFeeOnce()
    {
        var fee = _calculator.GetTollFee(_car, Passes.On(Dates.OrdinaryWeekday, "06:00", "06:30", "06:45"));

        Assert.Equal(Fees.Medium, fee);
    }

    // Bug: the 08:30-14:59 condition requires minute >= 30 in every hour.
    [Theory]
    [InlineData("09:00")]
    [InlineData("10:15")]
    [InlineData("12:00")]
    [InlineData("14:29:59")]
    public void GetTollFee_FirstHalfOfHourBetween0900And1429_ReturnsLowFee(string time)
    {
        var fee = _calculator.GetTollFee(Passes.At(Dates.OrdinaryWeekday, time), _car);

        Assert.Equal(Fees.Low, fee);
    }

    // Bug: dates[0] throws when there are no passes.
    [Fact]
    public void GetTollFee_NoPasses_ReturnsZero()
    {
        var fee = _calculator.GetTollFee(_car, []);

        Assert.Equal(Fees.None, fee);
    }

    // Bug: assumes the passes are sorted.
    [Fact]
    public void GetTollFee_UnsortedPasses_ReturnsSameAsSorted()
    {
        var sorted = Passes.On(Dates.OrdinaryWeekday, "06:00", "07:30", "15:30");
        var reversed = Enumerable.Reverse(sorted).ToArray();

        Assert.Equal(_calculator.GetTollFee(_car, sorted), _calculator.GetTollFee(_car, reversed));
    }

    // Caused by the Millisecond bug: separate charges never add up to the cap.
    [Fact]
    public void GetTollFee_SeparateChargesAboveDailyMax_ReturnsDailyMax()
    {
        var passes = Passes.On(Dates.OrdinaryWeekday, "06:00", "07:05", "08:10", "15:30", "16:35", "17:40");

        var fee = _calculator.GetTollFee(_car, passes);

        Assert.Equal(Fees.DailyMax, fee);
    }

    // Weekday public holidays in 2026.
    public static TheoryData<DateOnly> PublicHolidays2026 =>
    [
        new(2026, 1, 1),
        new(2026, 1, 6),
        new(2026, 4, 3),
        new(2026, 4, 6),
        new(2026, 5, 1),
        new(2026, 5, 14),
        new(2026, 12, 25),
    ];

    // Bug: holidays are only listed for 2013.
    [Theory]
    [MemberData(nameof(PublicHolidays2026))]
    public void GetTollFee_PublicHolidayOutside2013_ReturnsZero(DateOnly date)
    {
        var fee = _calculator.GetTollFee(Passes.At(date, "07:30"), _car);

        Assert.Equal(Fees.None, fee);
    }
}
