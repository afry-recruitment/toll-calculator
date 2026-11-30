using TollFeeCalculator;

namespace Tests;

internal class FakeVehicle(string type) : Vehicle
{
    public string GetVehicleType() => type;
}

public class TollCalculatorTests
{
    private readonly TollCalculator _calc = new();
    private readonly Vehicle _car = new Car();

    private static DateTime Weekday(int hour, int minute) => new(2026, 12, 1, hour, minute, 0);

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
    [InlineData(9, 0, 8)]
    [InlineData(9, 15, 8)]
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
    [InlineData(23, 0, 0)]
    public void Fee_depends_on_time_of_day(int hour, int minute, int expected)
    {
        Assert.Equal(expected, _calc.GetTollFee(Weekday(hour, minute), _car));
    }

    [Fact]
    public void Saturday_is_free() =>
        Assert.Equal(0, _calc.GetTollFee(new DateTime(2026, 12, 5, 7, 30, 0), _car));

    [Fact]
    public void Sunday_is_free() =>
        Assert.Equal(0, _calc.GetTollFee(new DateTime(2026, 12, 6, 7, 30, 0), _car));

    [Fact]
    public void Christmas_2013_is_free() =>
        Assert.Equal(0, _calc.GetTollFee(new DateTime(2013, 12, 25, 7, 30, 0), _car));

    [Fact]
    public void Christmas_in_other_years_is_free() =>
        Assert.Equal(0, _calc.GetTollFee(new DateTime(2026, 12, 25, 7, 30, 0), _car));

    [Fact]
    public void July_is_free() =>
        Assert.Equal(0, _calc.GetTollFee(new DateTime(2013, 7, 10, 7, 30, 0), _car));

    [Fact]
    public void Moving_holiday_is_free() =>
        Assert.Equal(0, _calc.GetTollFee(new DateTime(2026, 5, 14, 7, 30, 0), _car));

    [Fact]
    public void Day_before_holiday_is_free() =>
        Assert.Equal(0, _calc.GetTollFee(new DateTime(2026, 5, 13, 7, 30, 0), _car));

    [Fact]
    public void Two_days_before_holiday_is_charged() =>
        Assert.Equal(18, _calc.GetTollFee(new DateTime(2026, 5, 12, 7, 30, 0), _car));

    [Fact]
    public void Day_before_Christmas_Eve_is_charged() =>
        Assert.Equal(18, _calc.GetTollFee(new DateTime(2026, 12, 23, 7, 30, 0), _car));

    [Fact]
    public void Day_before_Midsummer_Eve_is_charged() =>
        Assert.Equal(18, _calc.GetTollFee(new DateTime(2026, 6, 18, 7, 30, 0), _car));

    [Fact]
    public void Day_before_New_Years_Eve_is_charged() =>
        Assert.Equal(18, _calc.GetTollFee(new DateTime(2026, 12, 30, 7, 30, 0), _car));

    [Fact]
    public void Car_is_charged() =>
        Assert.Equal(18, _calc.GetTollFee(Weekday(7, 30), _car));

    [Fact]
    public void Motorbike_is_free() =>
        Assert.Equal(0, _calc.GetTollFee(Weekday(7, 30), new Motorbike()));

    [Theory]
    [InlineData("Tractor")]
    [InlineData("Emergency")]
    [InlineData("Diplomat")]
    [InlineData("Foreign")]
    [InlineData("Military")]
    public void Toll_free_vehicle_types_are_free(string type) =>
        Assert.Equal(0, _calc.GetTollFee(Weekday(7, 30), new FakeVehicle(type)));

    [Theory]
    [InlineData("motorbike")]
    [InlineData("MILITARY")]
    public void Toll_free_match_ignores_case(string type) =>
        Assert.Equal(0, _calc.GetTollFee(Weekday(7, 30), new FakeVehicle(type)));

    [Theory]
    [InlineData("3")]
    [InlineData("Truck")]
    [InlineData("")]
    public void Unknown_vehicle_type_is_charged(string type) =>
        Assert.Equal(18, _calc.GetTollFee(Weekday(7, 30), new FakeVehicle(type)));

    [Fact]
    public void Null_vehicle_type_is_charged() =>
        Assert.Equal(18, _calc.GetTollFee(Weekday(7, 30), new FakeVehicle(null!)));

    [Fact]
    public void Null_vehicle_throws() =>
        Assert.Throws<ArgumentNullException>(() => _calc.GetTollFee(Weekday(7, 30), null!));

    [Fact]
    public void Two_passes_in_same_hour_charge_the_highest() =>
        Assert.Equal(13, _calc.GetTollFee(_car, [Weekday(6, 0), Weekday(6, 45)]));

    [Fact]
    public void Passes_more_than_an_hour_apart_are_both_charged() =>
        Assert.Equal(8 + 18, _calc.GetTollFee(_car, [Weekday(6, 0), Weekday(7, 30)]));

    [Fact]
    public void Pass_exactly_60_minutes_later_is_same_hour() =>
        Assert.Equal(18, _calc.GetTollFee(_car, [Weekday(6, 0), Weekday(7, 0)]));

    [Fact]
    public void Pass_61_minutes_later_is_new_hour() =>
        Assert.Equal(8 + 18, _calc.GetTollFee(_car, [Weekday(6, 0), Weekday(7, 1)]));

    [Fact]
    public void New_window_starts_after_the_first_hour() =>
        Assert.Equal(13 + 18, _calc.GetTollFee(_car, [Weekday(6, 0), Weekday(6, 50), Weekday(7, 40)]));

    [Fact]
    public void Free_pass_does_not_start_the_hour() =>
        Assert.Equal(18, _calc.GetTollFee(_car, [Weekday(5, 50), Weekday(6, 40), Weekday(7, 30)]));

    [Fact]
    public void Unsorted_passes_give_same_result() =>
        Assert.Equal(8 + 18, _calc.GetTollFee(_car, [Weekday(7, 30), Weekday(6, 0)]));

    [Fact]
    public void Daily_total_is_capped_at_60()
    {
        DateTime[] passes =
        [
            Weekday(6, 0), Weekday(7, 5), Weekday(8, 10),
            Weekday(15, 0), Weekday(16, 5), Weekday(17, 10),
        ];
        Assert.Equal(60, _calc.GetTollFee(_car, passes));
    }

    [Fact]
    public void No_passes_costs_nothing() =>
        Assert.Equal(0, _calc.GetTollFee(_car, []));

    [Fact]
    public void Null_passes_throws() =>
        Assert.Throws<ArgumentNullException>(() => _calc.GetTollFee(_car, null!));

    [Fact]
    public void Passes_from_different_days_throw() =>
        Assert.Throws<ArgumentException>(() =>
            _calc.GetTollFee(_car, [Weekday(7, 30), new DateTime(2026, 12, 2, 7, 30, 0)]));
}