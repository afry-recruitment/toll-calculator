using System.Globalization;
using TollFeeCalculator.Rules;
using TollFeeCalculator.Tests.Configuration;

namespace TollFeeCalculator.Tests.Rules;

// Summer time in 2026 runs from March 29 to October 25, so 05:00 UTC is 06:00 or 07:00 local.
public sealed class TollTimeZoneTests
{
    private readonly TollTimeZone _timeZone = new(ValidOptions.TimeZone);

    // 06:00-07:00 low fee, 07:00-08:00 high fee.
    private readonly FeeSchedule _schedule = new(ValidOptions.Create().FeeSchedule);

    [Theory]
    [InlineData("2026-03-27T05:00:00Z", "06:00", ValidOptions.LowFee)]
    [InlineData("2026-03-30T05:00:00Z", "07:00", ValidOptions.HighFee)]
    [InlineData("2026-10-23T05:00:00Z", "07:00", ValidOptions.HighFee)]
    [InlineData("2026-10-26T05:00:00Z", "06:00", ValidOptions.LowFee)]
    public void ToLocal_SameUtcTimeAroundDaylightSavingChange_LandsInLocalFeeBand(
        string pass, string expectedLocalTime, int expectedFee)
    {
        var localTime = TimeOnly.FromDateTime(_timeZone.ToLocal(Parse(pass)).DateTime);

        Assert.Equal(TimeOnly.Parse(expectedLocalTime, CultureInfo.InvariantCulture), localTime);
        Assert.Equal(expectedFee, _schedule.FeeAt(localTime));
    }

    [Theory]
    [InlineData("2026-03-30T07:00:00+02:00")]
    [InlineData("2026-03-30T05:00:00Z")]
    [InlineData("2026-03-30T06:00:00+01:00")]
    public void ToLocal_SameMomentWithDifferentOffsets_ReturnsSameLocalTime(string pass)
    {
        var expected = Parse("2026-03-30T07:00:00+02:00");

        var local = _timeZone.ToLocal(Parse(pass));

        Assert.Equal(expected.DateTime, local.DateTime);
        Assert.Equal(expected.Offset, local.Offset);
    }

    private static DateTimeOffset Parse(string value) =>
        DateTimeOffset.Parse(value, CultureInfo.InvariantCulture);
}
