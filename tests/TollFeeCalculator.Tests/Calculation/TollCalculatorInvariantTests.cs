using Microsoft.Extensions.Time.Testing;
using TollFeeCalculator.Tests.Configuration;

namespace TollFeeCalculator.Tests.Calculation;

// Random passes with fixed seeds, so a failure can be reproduced. The range covers
// the switch to summer time and Easter.
public sealed class TollCalculatorInvariantTests
{
    private const string VehicleId = "ABC123";
    private const string StockholmTimeZone = "Europe/Stockholm";
    private const int PassCount = 900;
    private const int PeriodDays = 60;
    private const int SecondsPerDay = 24 * 60 * 60;

    private static readonly DateTimeOffset PeriodStart = new(2026, 2, 15, 0, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan[] SenderOffsets = [TimeSpan.Zero, TimeSpan.FromHours(1), TimeSpan.FromHours(2)];
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly TollCalculator _calculator = new(ShippedOptions.Load(), new FakeTimeProvider(Now));

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void CalculatePeriod_ShuffledPasses_SameResult(int seed)
    {
        var random = new Random(seed);
        var passes = RandomPasses(random);
        var shuffled = passes.ToArray();
        random.Shuffle(shuffled);

        var expected = _calculator.CalculatePeriod(Request(passes));
        var actual = _calculator.CalculatePeriod(Request(shuffled));

        Assert.Equal(Describe(expected), Describe(actual));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void CalculatePeriod_RandomPasses_NoDayAboveDailyMax(int seed)
    {
        var result = _calculator.CalculatePeriod(Request(RandomPasses(new Random(seed))));

        Assert.Equal(CalculationStatus.Calculated, result.Status);
        Assert.Contains(result.Days, day => day.CapApplied);
        Assert.All(result.Days, day => Assert.InRange(day.Fee, ShippedFees.None, ShippedFees.DailyMax));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void CalculatePeriod_RandomPasses_EqualsSumOfEachDay(int seed)
    {
        var passes = RandomPasses(new Random(seed));
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(StockholmTimeZone);

        var period = _calculator.CalculatePeriod(Request(passes));
        var sumOfDays = passes
            .GroupBy(pass => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(pass, timeZone).DateTime))
            .Sum(day => _calculator.CalculateDay(Request([.. day])).TotalFee);

        Assert.Equal(sumOfDays, period.TotalFee);
    }

    private static DateTimeOffset[] RandomPasses(Random random) =>
        Enumerable.Range(0, PassCount)
            .Select(_ => PeriodStart
                .AddSeconds(random.Next(PeriodDays * SecondsPerDay))
                .ToOffset(SenderOffsets[random.Next(SenderOffsets.Length)]))
            .ToArray();

    private static VehicleTollRequest Request(DateTimeOffset[] passes) => new(VehicleId, VehicleType.Car, passes);

    // Records compare lists by reference, so compare a readable form instead.
    private static string Describe(VehicleTollResult result) =>
        string.Join(Environment.NewLine, result.Days.Select(day =>
            $"{day.Date} {day.Fee} {day.CapApplied} {day.FreeReason} " +
            string.Join(",", day.Charges.Select(charge => $"{charge.WindowStart:O}={charge.Fee}"))));
}
