using System.Globalization;
using TollFeeCalculator.Rules;
using static TollFeeCalculator.Tests.Configuration.ValidOptions;

namespace TollFeeCalculator.Tests.Rules;

// A small schedule with a gap. The real fee table is covered by the characterization tests.
public sealed class FeeScheduleTests
{
    private const int NoFee = 0;
    private const int MediumFee = 13;

    private readonly FeeSchedule _schedule = new(
    [
        Entry("06:00", "06:30", LowFee),
        Entry("06:30", "07:00", MediumFee),
        Entry("08:00", "09:00", HighFee),
    ]);

    [Theory]
    [InlineData("05:59:59", NoFee)]
    [InlineData("06:00", LowFee)]
    [InlineData("06:29:59", LowFee)]
    [InlineData("06:30", MediumFee)]
    [InlineData("06:59:59", MediumFee)]
    [InlineData("07:00", NoFee)]
    [InlineData("07:59:59", NoFee)]
    [InlineData("08:00", HighFee)]
    [InlineData("08:59:59", HighFee)]
    [InlineData("09:00", NoFee)]
    public void FeeAt_TimeOfDay_ReturnsFeeOfRangeContainingIt(string localTime, int expectedFee)
    {
        var fee = _schedule.FeeAt(TimeOnly.Parse(localTime, CultureInfo.InvariantCulture));

        Assert.Equal(expectedFee, fee);
    }
}
