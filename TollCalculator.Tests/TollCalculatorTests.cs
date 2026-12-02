using TollFeeCalculator;

namespace TollCalculatorTests;

public class TollCalculatorTests : IClassFixture<TollCalculator>
{
    private readonly TollCalculator _calculator;
    private readonly Car _car = new();

    // Wednesday, 2026-03-11 (normal non-holiday weekday)
    private static readonly DateOnly Weekday = new(2026, 3, 11);

    public TollCalculatorTests(TollCalculator calculator)
    {
        _calculator = calculator;
    }

    private static DateTime At(int hour, int minute, int second = 0) =>
        new(Weekday.Year, Weekday.Month, Weekday.Day, hour, minute, second);

    [Theory]
    [InlineData(5, 59, 0)]
    [InlineData(6, 0, 8)]
    [InlineData(6, 29, 8)]
    [InlineData(6, 30, 13)]
    [InlineData(6, 59, 13)]
    [InlineData(7, 0, 18)]
    [InlineData(7, 59, 18)]
    [InlineData(8, 0, 13)]
    [InlineData(8, 29, 13)]
    [InlineData(8, 30, 8)]
    [InlineData(14, 59, 8)]
    [InlineData(15, 0, 13)]
    [InlineData(15, 29, 13)]
    [InlineData(15, 30, 18)]
    [InlineData(16, 59, 18)]
    [InlineData(17, 0, 13)]
    [InlineData(17, 59, 13)]
    [InlineData(18, 0, 8)]
    [InlineData(18, 29, 8)]
    [InlineData(18, 30, 0)]
    public async Task SinglePass_ReturnsExpectedFeeForTimeOfDay(int hour, int minute, int expectedFee)
    {
        int fee = await _calculator.GetTollFeeAsync(_car, [At(hour, minute)]);

        Assert.Equal(expectedFee, fee);
    }

    [Fact]
    public async Task MultiplePassesWithinOneHour_ChargesHighestFeeOnly()
    {
        DateTime[] passes = [At(6, 15), At(6, 45), At(7, 10)];

        int fee = await _calculator.GetTollFeeAsync(_car, passes);

        Assert.Equal(18, fee);
    }

    [Fact]
    public async Task ExactSixtyMinutesApart_CountsAsSameHour()
    {
        DateTime[] passes = [At(6, 0), At(7, 0)];

        int fee = await _calculator.GetTollFeeAsync(_car, passes);

        Assert.Equal(18, fee);
    }

    [Fact]
    public async Task OverSixtyMinutesApart_ChargesBothIntervals()
    {
        DateTime[] passes = [At(6, 0), At(7, 1)];

        int fee = await _calculator.GetTollFeeAsync(_car, passes);

        Assert.Equal(26, fee);
    }

    [Fact]
    public async Task UnsortedTimestamps_CalculatesCorrectly()
    {
        DateTime[] passes = [At(7, 10), At(6, 15), At(6, 45)];

        int fee = await _calculator.GetTollFeeAsync(_car, passes);

        Assert.Equal(18, fee);
    }

    [Fact]
    public async Task FreePassBeforePaidPasses_DoesNotStartBillingWindow()
    {
        // 05:30 is free (0 SEK); 06:15 (8 SEK) and 06:45 (13 SEK) are 30 min apart -> 13 SEK
        DateTime[] passes = [At(5, 30), At(6, 15), At(6, 45)];

        int fee = await _calculator.GetTollFeeAsync(_car, passes);

        Assert.Equal(13, fee);
    }

    [Fact]
    public async Task DailyTotal_IsCappedAt60Sek()
    {
        DateTime[] passes =
        [
            At(6, 15),  // 8
            At(7, 30),  // 18
            At(9, 0),   // 8
            At(11, 0),  // 8
            At(13, 0),  // 8
            At(15, 30), // 18
            At(17, 0),  // 13
            At(18, 10), // 8
        ];

        int fee = await _calculator.GetTollFeeAsync(_car, passes);

        Assert.Equal(60, fee);
    }

    public static TheoryData<IVehicle> TollFreeVehicles =>
    [
        new Motorbike(),
        new Tractor(),
        new Emergency(),
        new Diplomat(),
        new Foreign(),
        new Military(),
    ];

    [Theory]
    [MemberData(nameof(TollFreeVehicles))]
    public async Task TollFreeVehicle_ReturnsZero(IVehicle vehicle)
    {
        int fee = await _calculator.GetTollFeeAsync(vehicle, [At(7, 15), At(15, 45)]);

        Assert.Equal(0, fee);
    }

    [Theory]
    [InlineData(2026, 3, 14)] // Saturday
    [InlineData(2026, 3, 15)] // Sunday
    public async Task Weekend_ReturnsZero(int year, int month, int day)
    {
        int fee = await _calculator.GetTollFeeAsync(_car, [new DateTime(year, month, day, 7, 30, 0)]);

        Assert.Equal(0, fee);
    }

    [Theory]
    [InlineData(2026, 1, 1)]   // New Year's Day
    [InlineData(2026, 6, 19)]  // Midsummer Eve
    [InlineData(2026, 12, 25)] // Christmas Day
    public async Task SwedishHoliday_ReturnsZero(int year, int month, int day)
    {
        int fee = await _calculator.GetTollFeeAsync(_car, [new DateTime(year, month, day, 7, 30, 0)]);

        Assert.Equal(0, fee);
    }

    [Fact]
    public async Task NullOrEmptyInputs_ReturnZero()
    {
        Assert.Equal(0, await _calculator.GetTollFeeAsync(_car, []));
        Assert.Equal(0, await _calculator.GetTollFeeAsync(_car, null!));
        Assert.Equal(0, await _calculator.GetTollFeeAsync(null!, [At(7, 30)]));
    }

    [Theory]
    [InlineData(2026, 3, 11, 2026, 3, 12)] // Different days
    [InlineData(2025, 3, 11, 2026, 3, 11)] // Same DayOfYear, different years
    public async Task DatesFromDifferentDays_ThrowsArgumentException(
        int y1, int m1, int d1,
        int y2, int m2, int d2)
    {
        DateTime[] passes =
        [
            new DateTime(y1, m1, d1, 7, 0, 0),
            new DateTime(y2, m2, d2, 7, 0, 0),
        ];

        await Assert.ThrowsAsync<ArgumentException>(() => _calculator.GetTollFeeAsync(_car, passes));
    }
}
