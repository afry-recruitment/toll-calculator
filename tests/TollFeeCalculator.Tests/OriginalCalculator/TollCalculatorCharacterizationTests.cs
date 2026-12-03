namespace TollFeeCalculator.Tests.OriginalCalculator;

// What the original calculator gets right. "Original behaviour" marks open questions.
public sealed class TollCalculatorCharacterizationTests
{
    private readonly TollCalculator _calculator = new();
    private readonly Vehicle _car = new Car();

    [Theory]
    [InlineData("00:00", Fees.None)]
    [InlineData("05:59:59", Fees.None)]
    [InlineData("06:00", Fees.Low)]
    [InlineData("06:29:59", Fees.Low)]
    [InlineData("06:30", Fees.Medium)]
    [InlineData("06:59:59", Fees.Medium)]
    [InlineData("07:00", Fees.High)]
    [InlineData("07:59:59", Fees.High)]
    [InlineData("08:00", Fees.Medium)]
    [InlineData("08:29:59", Fees.Medium)]
    [InlineData("08:30", Fees.Low)]
    [InlineData("08:59:59", Fees.Low)]
    [InlineData("14:30", Fees.Low)]
    [InlineData("14:59:59", Fees.Low)]
    [InlineData("15:00", Fees.Medium)]
    [InlineData("15:29:59", Fees.Medium)]
    [InlineData("15:30", Fees.High)]
    [InlineData("16:59:59", Fees.High)]
    [InlineData("17:00", Fees.Medium)]
    [InlineData("17:59:59", Fees.Medium)]
    [InlineData("18:00", Fees.Low)]
    [InlineData("18:29:59", Fees.Low)]
    [InlineData("18:30", Fees.None)]
    [InlineData("23:59:59", Fees.None)]
    public void GetTollFee_PassOnOrdinaryWeekday_ReturnsFeeForTimeOfDay(string time, int expectedFee)
    {
        var fee = _calculator.GetTollFee(Passes.At(Dates.OrdinaryWeekday, time), _car);

        Assert.Equal(expectedFee, fee);
    }

    [Fact]
    public void GetTollFee_SinglePass_ReturnsFeeOfThatPass()
    {
        var fee = _calculator.GetTollFee(_car, Passes.On(Dates.OrdinaryWeekday, "07:30"));

        Assert.Equal(Fees.High, fee);
    }

    [Fact]
    public void GetTollFee_TwoPassesWithinHourSecondHigher_ChargesHigherFee()
    {
        var fee = _calculator.GetTollFee(_car, Passes.On(Dates.OrdinaryWeekday, "06:00", "06:30"));

        Assert.Equal(Fees.Medium, fee);
    }

    [Fact]
    public void GetTollFee_TwoPassesWithinHourFirstHigher_ChargesHigherFee()
    {
        var fee = _calculator.GetTollFee(_car, Passes.On(Dates.OrdinaryWeekday, "07:30", "08:15"));

        Assert.Equal(Fees.High, fee);
    }

    public static TheoryData<DateOnly> WeekendDays => [Dates.Saturday, Dates.Sunday];

    [Theory]
    [MemberData(nameof(WeekendDays))]
    public void GetTollFee_Weekend_ReturnsZero(DateOnly date)
    {
        var fee = _calculator.GetTollFee(Passes.At(date, "07:30"), _car);

        Assert.Equal(Fees.None, fee);
    }

    /// <summary>
    /// Every weekday the original code lists as toll-free in 2013. They turn out to be the Swedish
    /// public holidays plus the day before each (Nov 1 is the day before All Saints' Day, Nov 2).
    /// </summary>
    public static TheoryData<DateOnly> TollFreeWeekdays2013 =>
    [
        new(2013, 1, 1),
        new(2013, 3, 28),
        new(2013, 3, 29),
        new(2013, 4, 1),
        new(2013, 4, 30),
        new(2013, 5, 1),
        new(2013, 5, 8),
        new(2013, 5, 9),
        new(2013, 6, 5),
        new(2013, 6, 6),
        new(2013, 6, 21),
        new(2013, 11, 1),
        new(2013, 12, 24),
        new(2013, 12, 25),
        new(2013, 12, 26),
        new(2013, 12, 31),
    ];

    [Theory]
    [MemberData(nameof(TollFreeWeekdays2013))]
    public void GetTollFee_TollFreeDateIn2013_ReturnsZero(DateOnly date)
    {
        var fee = _calculator.GetTollFee(Passes.At(date, "07:30"), _car);

        Assert.Equal(Fees.None, fee);
    }

    // Original behaviour, not in the requirements.
    [Fact]
    public void GetTollFee_WeekdayInJuly2013_ReturnsZero()
    {
        var julyWeekday = new DateOnly(2013, 7, 10);

        var fee = _calculator.GetTollFee(Passes.At(julyWeekday, "07:30"), _car);

        Assert.Equal(Fees.None, fee);
    }

    [Theory]
    [InlineData("Motorbike")]
    [InlineData("Tractor")]
    [InlineData("Emergency")]
    [InlineData("Diplomat")]
    [InlineData("Foreign")]
    [InlineData("Military")]
    public void GetTollFee_TollFreeVehicleType_ReturnsZero(string vehicleType)
    {
        var vehicle = new TestVehicle(vehicleType);

        var fee = _calculator.GetTollFee(vehicle, Passes.On(Dates.OrdinaryWeekday, "07:30", "16:00"));

        Assert.Equal(Fees.None, fee);
    }

    [Fact]
    public void GetTollFee_Motorbike_ReturnsZero()
    {
        var fee = _calculator.GetTollFee(new Motorbike(), Passes.On(Dates.OrdinaryWeekday, "07:30"));

        Assert.Equal(Fees.None, fee);
    }

    // Original behaviour: a null vehicle is charged like a car.
    [Fact]
    public void GetTollFee_NullVehicle_ChargesLikeCar()
    {
        var fee = _calculator.GetTollFee(Passes.At(Dates.OrdinaryWeekday, "07:30"), null!);

        Assert.Equal(Fees.High, fee);
    }
}
