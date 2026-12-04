namespace TollFeeCalculator.Tests.Contracts;

public sealed class VehicleTollResultTests
{
    private const string VehicleId = "ABC123";
    private const int FirstDayFee = 18;
    private const int SecondDayFee = 60;

    private static readonly DateOnly FirstDay = new(2026, 3, 2);
    private static readonly DateOnly SecondDay = new(2026, 3, 3);
    private static readonly CalculationIssue SomeError = new("SomeError", "Something is wrong with the request.");

    [Fact]
    public void Calculated_SeveralDays_TotalIsSumOfDays()
    {
        var result = VehicleTollResult.Calculated(VehicleId, [Day(FirstDay, FirstDayFee), Day(SecondDay, SecondDayFee)], []);

        Assert.Equal(CalculationStatus.Calculated, result.Status);
        Assert.Equal(FirstDayFee + SecondDayFee, result.TotalFee);
        Assert.Equal(VehicleId, result.VehicleId);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Calculated_CallerChangesDaysAfterwards_ResultIsUnchanged()
    {
        var days = new List<DailyFee> { Day(FirstDay, FirstDayFee) };
        var result = VehicleTollResult.Calculated(VehicleId, days, []);

        days.Add(Day(SecondDay, SecondDayFee));

        Assert.Single(result.Days);
        Assert.Equal(FirstDayFee, result.TotalFee);
    }

    [Fact]
    public void Rejected_WithErrors_HasNoTotalAndNoDays()
    {
        var result = VehicleTollResult.Rejected(VehicleId, [SomeError], []);

        Assert.Equal(CalculationStatus.Rejected, result.Status);
        Assert.Equal(0, result.TotalFee);
        Assert.Empty(result.Days);
        Assert.Equal([SomeError], result.Errors);
    }

    [Fact]
    public void Rejected_WithoutErrors_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => VehicleTollResult.Rejected(VehicleId, [], []));
    }

    [Fact]
    public void Failed_WithError_HasNoTotalAndNoDays()
    {
        var result = VehicleTollResult.Failed(VehicleId, SomeError);

        Assert.Equal(CalculationStatus.Failed, result.Status);
        Assert.Equal(0, result.TotalFee);
        Assert.Empty(result.Days);
        Assert.Equal([SomeError], result.Errors);
    }

    [Fact]
    public void Calculated_NullVehicleId_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => VehicleTollResult.Calculated(null!, [], []));
    }

    private static DailyFee Day(DateOnly date, int fee) =>
        new(date, fee, CapApplied: false, Charges: [], FreeReason: null);
}
