using Tolling.Vehicles;

namespace Tolling.Tests;

public record Vehicle(VehicleType VehicleType) : IVehicle;

public class TollCalculatorTests
{
    private static readonly DateOnly _ordinaryWeekday = new(2026, 12, 1);
    private static readonly Vehicle _car = new(VehicleType.Car);

    private readonly TollCalculator _sut = new();

    [Fact]
    public void Car_PassesWithinAnHour_ChargesHighestFeeOnce()
    {
        TimeOnly[] passes = [new(6, 50), new(7, 10)];

        decimal fee = _sut.GetTollFee(_car, _ordinaryWeekday, passes);

        Assert.Equal(18m, fee);
    }

    [Fact]
    public void Car_PassesExactlyOneHourApart_ChargesTwice()
    {
        TimeOnly[] passes = [new(6, 15), new(7, 15)];

        decimal fee = _sut.GetTollFee(_car, _ordinaryWeekday, passes);

        Assert.Equal(26m, fee);
    }

    [Fact]
    public void Car_HourStartsAtFirstPass_DoesNotSlideWithEachPass()
    {
        TimeOnly[] passes = [new(6, 20), new(7, 15), new(7, 25), new(8, 10)];

        decimal fee = _sut.GetTollFee(_car, _ordinaryWeekday, passes);

        Assert.Equal(36m, fee);
    }

    [Fact]
    public void Car_UnsortedPasses_AreChargedAsIfSorted()
    {
        TimeOnly[] passes = [new(7, 25), new(6, 20), new(8, 10), new(7, 15)];

        decimal fee = _sut.GetTollFee(_car, _ordinaryWeekday, passes);

        Assert.Equal(36m, fee);
    }

    [Fact]
    public void Car_PassesInSeparateHours_SumsFees()
    {
        TimeOnly[] passes = [new(6, 15), new(10, 0), new(15, 45)];

        decimal fee = _sut.GetTollFee(_car, _ordinaryWeekday, passes);

        Assert.Equal(34m, fee);
    }

    [Fact]
    public void Car_DailyFeeAbove60_IsCappedAt60()
    {
        TimeOnly[] passes = [new(6, 20), new(6, 50), new(7, 30), new(15, 40), new(16, 10), new(17, 20)];

        decimal fee = _sut.GetTollFee(_car, _ordinaryWeekday, passes);

        Assert.Equal(60m, fee);
    }

    [Fact]
    public void TollFreeVehicle_ChargesNothing()
    {
        Vehicle motorbike = new(VehicleType.Motorbike);

        decimal fee = _sut.GetTollFee(motorbike, _ordinaryWeekday, [new(7, 15)]);

        Assert.Equal(0m, fee);
    }

    [Fact]
    public void Car_TollFreeDay_ChargesNothing()
    {
        DateOnly saturday = new(2026, 11, 28);

        decimal fee = _sut.GetTollFee(_car, saturday, [new(7, 15)]);

        Assert.Equal(0m, fee);
    }

    [Fact]
    public void Car_NoPasses_ChargesNothing()
    {
        decimal fee = _sut.GetTollFee(_car, _ordinaryWeekday, []);

        Assert.Equal(0m, fee);
    }

    [Fact]
    public void UnknownVehicle_ThrowsArgumentException()
    {
        Vehicle unknown = new(VehicleType.Unknown);

        Assert.Throws<ArgumentException>(() => _sut.GetTollFee(unknown, _ordinaryWeekday, [new(7, 15)]));
    }

    [Fact]
    public void NullVehicle_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _sut.GetTollFee(null!, _ordinaryWeekday, [new(7, 15)]));
    }

    [Fact]
    public void NullPasses_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _sut.GetTollFee(_car, _ordinaryWeekday, null!));
    }
}
