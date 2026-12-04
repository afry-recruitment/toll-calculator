using System.Globalization;
using Microsoft.Extensions.Time.Testing;
using TollFeeCalculator.Tests.Configuration;

namespace TollFeeCalculator.Tests.Calculation;

public sealed class TollCalculatorTests
{
    private const string VehicleId = "ABC123";
    private const string WinterOffset = "+01:00";
    private const int UndefinedVehicleType = 99;

    // A normal Tuesday: not near a holiday and not in July.
    private static readonly DateOnly OrdinaryWeekday = new(2026, 2, 3);
    private static readonly DateOnly Saturday = new(2026, 2, 7);
    private static readonly DateOnly ChristmasDay = new(2026, 12, 25);
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly TollCalculator _calculator = new(ShippedOptions.Load(), new FakeTimeProvider(Now));

    [Theory]
    [InlineData("00:00", ShippedFees.None)]
    [InlineData("05:59:59", ShippedFees.None)]
    [InlineData("06:00", ShippedFees.Low)]
    [InlineData("06:29:59", ShippedFees.Low)]
    [InlineData("06:30", ShippedFees.Medium)]
    [InlineData("06:59:59", ShippedFees.Medium)]
    [InlineData("07:00", ShippedFees.High)]
    [InlineData("07:59:59", ShippedFees.High)]
    [InlineData("08:00", ShippedFees.Medium)]
    [InlineData("08:29:59", ShippedFees.Medium)]
    [InlineData("08:30", ShippedFees.Low)]
    [InlineData("09:00", ShippedFees.Low)]
    [InlineData("10:15", ShippedFees.Low)]
    [InlineData("12:00", ShippedFees.Low)]
    [InlineData("14:29:59", ShippedFees.Low)]
    [InlineData("14:59:59", ShippedFees.Low)]
    [InlineData("15:00", ShippedFees.Medium)]
    [InlineData("15:29:59", ShippedFees.Medium)]
    [InlineData("15:30", ShippedFees.High)]
    [InlineData("16:59:59", ShippedFees.High)]
    [InlineData("17:00", ShippedFees.Medium)]
    [InlineData("17:59:59", ShippedFees.Medium)]
    [InlineData("18:00", ShippedFees.Low)]
    [InlineData("18:29:59", ShippedFees.Low)]
    [InlineData("18:30", ShippedFees.None)]
    [InlineData("23:59:59", ShippedFees.None)]
    public void CalculateDay_SinglePass_ChargesFeeForTimeOfDay(string time, int expectedFee)
    {
        var result = _calculator.CalculateDay(Request(OrdinaryWeekday, time));

        Assert.Equal(expectedFee, result.TotalFee);
    }

    [Fact]
    public void CalculateDay_PassesMoreThanAnHourApart_ChargesEachPass()
    {
        var result = _calculator.CalculateDay(Request(OrdinaryWeekday, "06:15", "15:45"));

        Assert.Equal(ShippedFees.Low + ShippedFees.High, result.TotalFee);
    }

    [Fact]
    public void CalculateDay_PassAfterFirstWindowEnds_OpensNewWindowFromThatPass()
    {
        var result = _calculator.CalculateDay(Request(OrdinaryWeekday, "06:00", "07:30", "08:15"));

        Assert.Equal(ShippedFees.Low + ShippedFees.High, result.TotalFee);
    }

    [Fact]
    public void CalculateDay_ThreePassesWithinHour_ChargesHighestFeeOnce()
    {
        var result = _calculator.CalculateDay(Request(OrdinaryWeekday, "06:00", "06:30", "06:45"));

        Assert.Equal(ShippedFees.Medium, result.TotalFee);
    }

    [Fact]
    public void CalculateDay_FirstPassInWindowIsHighest_ChargesFirstPass()
    {
        var result = _calculator.CalculateDay(Request(OrdinaryWeekday, "07:30", "08:15"));

        Assert.Equal(ShippedFees.High, result.TotalFee);
    }

    [Theory]
    [InlineData("06:59:59", ShippedFees.Medium)]
    [InlineData("07:00", ShippedFees.Low + ShippedFees.High)]
    public void CalculateDay_SecondPassAtWindowEnd_OnlyJoinsWindowBeforeTheHourIsUp(string secondPass, int expectedFee)
    {
        var result = _calculator.CalculateDay(Request(OrdinaryWeekday, "06:00", secondPass));

        Assert.Equal(expectedFee, result.TotalFee);
    }

    [Fact]
    public void CalculateDay_FreePassBeforeChargedPasses_DoesNotOpenWindow()
    {
        var result = _calculator.CalculateDay(Request(OrdinaryWeekday, "05:50", "06:20", "06:55"));

        Assert.Equal(ShippedFees.Medium, result.TotalFee);
    }

    [Fact]
    public void CalculateDay_SeparateChargesAboveDailyMax_ChargesDailyMax()
    {
        var result = _calculator.CalculateDay(
            Request(OrdinaryWeekday, "06:00", "07:05", "08:10", "15:30", "16:35", "17:40"));

        var day = Assert.Single(result.Days);
        Assert.Equal(ShippedFees.DailyMax, day.Fee);
        Assert.True(day.CapApplied);
    }

    [Fact]
    public void CalculateDay_NoPasses_ChargesNothing()
    {
        var result = _calculator.CalculateDay(new VehicleTollRequest(VehicleId, VehicleType.Car, []));

        Assert.Equal(CalculationStatus.Calculated, result.Status);
        Assert.Equal(ShippedFees.None, result.TotalFee);
        Assert.Empty(result.Days);
    }

    [Fact]
    public void CalculateDay_UnsortedPasses_SameTotalAsSorted()
    {
        var sorted = _calculator.CalculateDay(Request(OrdinaryWeekday, "06:00", "07:30", "15:30"));
        var reversed = _calculator.CalculateDay(Request(OrdinaryWeekday, "15:30", "07:30", "06:00"));

        Assert.Equal(sorted.TotalFee, reversed.TotalFee);
    }

    [Fact]
    public void CalculateDay_SamePassSentTwice_ChargesOnceWithWarning()
    {
        var result = _calculator.CalculateDay(Request(OrdinaryWeekday, "07:30", "07:30"));

        Assert.Equal(ShippedFees.High, result.TotalFee);
        Assert.Equal(IssueCodes.DuplicatePasses, Assert.Single(result.Warnings).Code);
    }

    [Fact]
    public void CalculateDay_ChargedWindow_KeepsPassesAsSentAndShowsLocalStart()
    {
        var first = Pass(OrdinaryWeekday, "06:00");
        var secondInUtc = Pass(OrdinaryWeekday, "06:20").ToUniversalTime();

        var result = _calculator.CalculateDay(new VehicleTollRequest(VehicleId, VehicleType.Car, [first, secondInUtc]));

        var charge = Assert.Single(Assert.Single(result.Days).Charges);
        Assert.Equal([first, secondInUtc], charge.Passes);
        Assert.Equal(TimeSpan.Zero, charge.Passes[1].Offset);
        Assert.Equal(first.Offset, charge.WindowStart.Offset);
        Assert.Equal(ShippedFees.Low, charge.Fee);
    }

    [Fact]
    public void CalculateDay_PassesOnTwoLocalDays_IsRejected()
    {
        var passes = new[] { Pass(OrdinaryWeekday, "07:30"), Pass(OrdinaryWeekday.AddDays(1), "07:30") };

        var result = _calculator.CalculateDay(new VehicleTollRequest(VehicleId, VehicleType.Car, passes));

        Assert.Equal(CalculationStatus.Rejected, result.Status);
        Assert.Equal(IssueCodes.PassesOnSeveralDays, Assert.Single(result.Errors).Code);
    }

    [Fact]
    public void CalculatePeriod_PassesOnSeveralDays_ReturnsOneDayEachInDateOrder()
    {
        var nextDay = OrdinaryWeekday.AddDays(1);
        var passes = new[] { Pass(nextDay, "07:30"), Pass(OrdinaryWeekday, "06:00") };

        var result = _calculator.CalculatePeriod(new VehicleTollRequest(VehicleId, VehicleType.Car, passes));

        Assert.Equal([OrdinaryWeekday, nextDay], result.Days.Select(day => day.Date));
        Assert.Equal(ShippedFees.Low + ShippedFees.High, result.TotalFee);
    }

    [Fact]
    public void CalculatePeriod_PassJustAfterLocalMidnight_CountsForLocalDate()
    {
        var justAfterMidnightLocal = OrdinaryWeekday.ToDateTime(new TimeOnly(23, 30));
        var pass = new DateTimeOffset(justAfterMidnightLocal, TimeSpan.Zero);

        var result = _calculator.CalculatePeriod(new VehicleTollRequest(VehicleId, VehicleType.Car, [pass]));

        Assert.Equal(OrdinaryWeekday.AddDays(1), Assert.Single(result.Days).Date);
    }

    [Theory]
    [InlineData(VehicleType.Motorbike)]
    [InlineData(VehicleType.Tractor)]
    [InlineData(VehicleType.Emergency)]
    [InlineData(VehicleType.Diplomat)]
    [InlineData(VehicleType.Foreign)]
    [InlineData(VehicleType.Military)]
    public void CalculateDay_TollFreeVehicle_ChargesNothing(VehicleType vehicleType)
    {
        var request = Request(OrdinaryWeekday, "07:30", "16:00") with { VehicleType = vehicleType };

        var result = _calculator.CalculateDay(request);

        Assert.Equal(ShippedFees.None, result.TotalFee);
        Assert.Equal(TollFreeReason.TollFreeVehicle, Assert.Single(result.Days).FreeReason);
    }

    public static TheoryData<DateOnly, TollFreeReason> FreeDays => new()
    {
        { Saturday, TollFreeReason.Weekend },
        { ChristmasDay, TollFreeReason.PublicHoliday },
    };

    [Theory]
    [MemberData(nameof(FreeDays))]
    public void CalculateDay_FreeDay_ChargesNothingAndSaysWhy(DateOnly date, TollFreeReason expectedReason)
    {
        var result = _calculator.CalculateDay(Request(date, "07:30"));

        Assert.Equal(ShippedFees.None, result.TotalFee);
        Assert.Equal(expectedReason, Assert.Single(result.Days).FreeReason);
    }

    [Fact]
    public void CalculateDay_UndefinedVehicleType_IsRejectedWithoutFee()
    {
        var request = Request(OrdinaryWeekday, "07:30") with { VehicleType = (VehicleType)UndefinedVehicleType };

        var result = _calculator.CalculateDay(request);

        Assert.Equal(CalculationStatus.Rejected, result.Status);
        Assert.Equal(ShippedFees.None, result.TotalFee);
        Assert.Empty(result.Days);
    }

    [Fact]
    public void CalculateDay_NullRequest_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _calculator.CalculateDay(null!));
    }

    [Fact]
    public void Constructor_InvalidOptions_ThrowsArgumentException()
    {
        var options = ShippedOptions.Load() with { DailyMaxFee = 0 };

        Assert.Throws<ArgumentException>(() => new TollCalculator(options, TimeProvider.System));
    }

    private static VehicleTollRequest Request(DateOnly date, params string[] localTimes) =>
        new(VehicleId, VehicleType.Car, localTimes.Select(time => Pass(date, time)).ToArray());

    private static DateTimeOffset Pass(DateOnly date, string localTime) =>
        DateTimeOffset.Parse(
            $"{date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}T{localTime}{WinterOffset}",
            CultureInfo.InvariantCulture);
}
