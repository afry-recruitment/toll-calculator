using Microsoft.Extensions.Options;
using TollFeeCalculator.Configuration;

namespace TollFeeCalculator.Tests.Configuration;

public sealed class TollFeeOptionsValidatorTests
{
    private const int MinutesPerDay = 24 * 60;
    private const int UndefinedVehicleType = 99;
    private const int December = 12;

    private readonly TollFeeOptionsValidator _validator = new();

    [Fact]
    public void Validate_ValidOptions_Succeeds()
    {
        var result = _validator.Validate(Options.DefaultName, ValidOptions.Create());

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Validate_NullOptions_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _validator.Validate(Options.DefaultName, null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Validate_MissingTimeZone_FailsOnTimeZone(string timeZone)
    {
        var options = ValidOptions.Create() with { TimeZone = timeZone };

        AssertSingleFailure(options, "TollFee:TimeZone");
    }

    [Fact]
    public void Validate_UnknownTimeZone_FailsOnTimeZone()
    {
        var options = ValidOptions.Create() with { TimeZone = "Europe/Atlantis" };

        AssertSingleFailure(options, "TollFee:TimeZone");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_DailyMaxFeeNotPositive_FailsOnDailyMaxFee(int dailyMaxFee)
    {
        var options = ValidOptions.Create() with { DailyMaxFee = dailyMaxFee };

        AssertSingleFailure(options, "TollFee:DailyMaxFee");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(MinutesPerDay + 1)]
    public void Validate_SingleChargeWindowOutOfRange_FailsOnSingleChargeWindow(int windowMinutes)
    {
        var options = ValidOptions.Create() with { SingleChargeWindowMinutes = windowMinutes };

        AssertSingleFailure(options, "TollFee:SingleChargeWindowMinutes");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(MinutesPerDay)]
    public void Validate_SingleChargeWindowAtLimit_Succeeds(int windowMinutes)
    {
        var options = ValidOptions.Create() with { SingleChargeWindowMinutes = windowMinutes };

        Assert.True(_validator.Validate(Options.DefaultName, options).Succeeded);
    }

    [Fact]
    public void Validate_EmptyFeeSchedule_FailsOnFeeSchedule()
    {
        var options = ValidOptions.Create() with { FeeSchedule = [] };

        AssertSingleFailure(options, "TollFee:FeeSchedule");
    }

    [Theory]
    [InlineData("07:00", "07:00")]
    [InlineData("07:30", "07:00")]
    public void Validate_RangeFromNotBeforeUntil_FailsOnThatRange(string from, string until)
    {
        var options = ValidOptions.Create() with
        {
            FeeSchedule = [ValidOptions.Entry(from, until, ValidOptions.LowFee)],
        };

        AssertSingleFailure(options, "TollFee:FeeSchedule:0");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_FeeNotPositive_FailsOnThatRange(int fee)
    {
        var options = ValidOptions.Create() with
        {
            FeeSchedule = [ValidOptions.Entry("06:00", "07:00", fee)],
        };

        AssertSingleFailure(options, "TollFee:FeeSchedule:0");
    }

    [Fact]
    public void Validate_FeeAboveDailyMax_FailsOnThatRange()
    {
        var options = ValidOptions.Create() with
        {
            FeeSchedule = [ValidOptions.Entry("06:00", "07:00", ValidOptions.DailyMaxFee + 1)],
        };

        AssertSingleFailure(options, "TollFee:FeeSchedule:0");
    }

    [Fact]
    public void Validate_FeeEqualToDailyMax_Succeeds()
    {
        var options = ValidOptions.Create() with
        {
            FeeSchedule = [ValidOptions.Entry("06:00", "07:00", ValidOptions.DailyMaxFee)],
        };

        Assert.True(_validator.Validate(Options.DefaultName, options).Succeeded);
    }

    [Fact]
    public void Validate_RangesNotSorted_FailsOnOutOfOrderRange()
    {
        var options = ValidOptions.Create() with
        {
            FeeSchedule =
            [
                ValidOptions.Entry("07:00", "08:00", ValidOptions.HighFee),
                ValidOptions.Entry("06:00", "07:00", ValidOptions.LowFee),
            ],
        };

        var failure = AssertSingleFailure(options, "TollFee:FeeSchedule:1");
        Assert.Contains("sorted", failure, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_RangesOverlap_FailsOnOverlappingRange()
    {
        var options = ValidOptions.Create() with
        {
            FeeSchedule =
            [
                ValidOptions.Entry("06:00", "07:00", ValidOptions.LowFee),
                ValidOptions.Entry("06:30", "08:00", ValidOptions.HighFee),
            ],
        };

        var failure = AssertSingleFailure(options, "TollFee:FeeSchedule:1");
        Assert.Contains("overlaps", failure, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(UndefinedVehicleType)]
    public void Validate_UndefinedTollFreeVehicleType_FailsOnThatType(int vehicleType)
    {
        var options = ValidOptions.Create() with { TollFreeVehicleTypes = [(VehicleType)vehicleType] };

        AssertSingleFailure(options, "TollFee:TollFreeVehicleTypes:0");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(December + 1)]
    public void Validate_TollFreeMonthOutOfRange_FailsOnThatMonth(int month)
    {
        var options = ValidOptions.Create() with
        {
            TollFreeDates = ValidOptions.Create().TollFreeDates with { TollFreeMonths = [month] },
        };

        AssertSingleFailure(options, "TollFee:TollFreeDates:TollFreeMonths:0");
    }

    [Fact]
    public void Validate_MissingTollFreeDates_FailsOnTollFreeDates()
    {
        var options = ValidOptions.Create() with { TollFreeDates = null! };

        AssertSingleFailure(options, "TollFee:TollFreeDates");
    }

    [Fact]
    public void Validate_MaxPassesPerVehicleNotPositive_FailsOnMaxPassesPerVehicle()
    {
        var options = ValidOptions.Create() with
        {
            Limits = ValidOptions.Create().Limits with { MaxPassesPerVehicle = 0 },
        };

        AssertSingleFailure(options, "TollFee:Limits:MaxPassesPerVehicle");
    }

    [Fact]
    public void Validate_MaxPeriodDaysNotPositive_FailsOnMaxPeriodDays()
    {
        var options = ValidOptions.Create() with
        {
            Limits = ValidOptions.Create().Limits with { MaxPeriodDays = 0 },
        };

        AssertSingleFailure(options, "TollFee:Limits:MaxPeriodDays");
    }

    [Fact]
    public void Validate_NegativeClockSkew_FailsOnAllowedClockSkew()
    {
        var options = ValidOptions.Create() with
        {
            Limits = ValidOptions.Create().Limits with { AllowedClockSkewMinutes = -1 },
        };

        AssertSingleFailure(options, "TollFee:Limits:AllowedClockSkewMinutes");
    }

    [Fact]
    public void Validate_ZeroClockSkew_Succeeds()
    {
        var options = ValidOptions.Create() with
        {
            Limits = ValidOptions.Create().Limits with { AllowedClockSkewMinutes = 0 },
        };

        Assert.True(_validator.Validate(Options.DefaultName, options).Succeeded);
    }

    [Fact]
    public void Validate_MissingLimits_FailsOnLimits()
    {
        var options = ValidOptions.Create() with { Limits = null! };

        AssertSingleFailure(options, "TollFee:Limits");
    }

    [Fact]
    public void Validate_SeveralProblems_ReportsEveryError()
    {
        var options = ValidOptions.Create() with
        {
            TimeZone = string.Empty,
            DailyMaxFee = 0,
            FeeSchedule = [],
            Limits = ValidOptions.Create().Limits with { MaxPeriodDays = 0 },
        };

        var result = _validator.Validate(Options.DefaultName, options);

        Assert.True(result.Failed);
        Assert.Collection(
            result.Failures!,
            failure => Assert.StartsWith("TollFee:TimeZone", failure, StringComparison.Ordinal),
            failure => Assert.StartsWith("TollFee:DailyMaxFee", failure, StringComparison.Ordinal),
            failure => Assert.StartsWith("TollFee:FeeSchedule", failure, StringComparison.Ordinal),
            failure => Assert.StartsWith("TollFee:Limits:MaxPeriodDays", failure, StringComparison.Ordinal));
    }

    private string AssertSingleFailure(TollFeeOptions options, string expectedKey)
    {
        var result = _validator.Validate(Options.DefaultName, options);

        Assert.True(result.Failed);
        var failure = Assert.Single(result.Failures!);
        Assert.StartsWith(expectedKey, failure, StringComparison.Ordinal);
        return failure;
    }
}
