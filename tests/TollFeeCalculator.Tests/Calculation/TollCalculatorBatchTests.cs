using System.Collections;
using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using TollFeeCalculator.Tests.Configuration;

namespace TollFeeCalculator.Tests.Calculation;

public sealed class TollCalculatorBatchTests
{
    private const string FirstVehicle = "ABC123";
    private const string SecondVehicle = "DEF456";
    private const string ThirdVehicle = "GHI789";
    private const int SecondPosition = 1;

    private static readonly DateTimeOffset RushHourPass = new(2026, 2, 3, 7, 30, 0, TimeSpan.FromHours(1));
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly FakeLogger<TollCalculator> _logger = new();
    private readonly TollCalculator _calculator;

    public TollCalculatorBatchTests()
    {
        _calculator = new TollCalculator(ShippedOptions.Load(), new FakeTimeProvider(Now), _logger);
    }

    [Fact]
    public void CalculateBatch_SeveralVehicles_ReturnsResultsInInputOrder()
    {
        var results = _calculator.CalculateBatch([Car(ThirdVehicle), Car(FirstVehicle), Car(SecondVehicle)]).ToList();

        Assert.Equal([ThirdVehicle, FirstVehicle, SecondVehicle], results.Select(result => result.VehicleId));
        Assert.All(results, result => Assert.Equal(ShippedFees.High, result.TotalFee));
    }

    [Fact]
    public void CalculateBatch_InvalidVehicle_IsRejectedAndOthersAreCalculated()
    {
        var invalid = Car(SecondVehicle) with { VehicleId = string.Empty };

        var results = _calculator.CalculateBatch([Car(FirstVehicle), invalid, Car(ThirdVehicle)]).ToList();

        Assert.Equal(
            [CalculationStatus.Calculated, CalculationStatus.Rejected, CalculationStatus.Calculated],
            results.Select(result => result.Status));
    }

    [Fact]
    public void CalculateBatch_VehicleThrows_FailsThatVehicleAndContinues()
    {
        var failing = new VehicleTollRequest(SecondVehicle, VehicleType.Car, new ThrowingPasses());

        var results = _calculator.CalculateBatch([Car(FirstVehicle), failing, Car(ThirdVehicle)]).ToList();

        Assert.Equal(
            [CalculationStatus.Calculated, CalculationStatus.Failed, CalculationStatus.Calculated],
            results.Select(result => result.Status));
        Assert.Equal(IssueCodes.UnexpectedError, Assert.Single(results[1].Errors).Code);
    }

    [Fact]
    public void CalculateBatch_VehicleThrows_LogsPositionButNotVehicleId()
    {
        var failing = new VehicleTollRequest(SecondVehicle, VehicleType.Car, new ThrowingPasses());

        _ = _calculator.CalculateBatch([Car(FirstVehicle), failing]).ToList();

        var record = Assert.Single(_logger.Collector.GetSnapshot());
        Assert.Equal(LogLevel.Error, record.Level);
        Assert.IsType<InvalidOperationException>(record.Exception);
        Assert.Equal(SecondPosition.ToString(CultureInfo.InvariantCulture), record.GetStructuredStateValue("Position"));
        Assert.DoesNotContain(SecondVehicle, record.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(record.StructuredState ?? [], pair => pair.Value == SecondVehicle);
    }

    [Fact]
    public void CalculateBatch_SameVehicleIdTwice_RejectsSecond()
    {
        var results = _calculator.CalculateBatch([Car(FirstVehicle), Car(FirstVehicle)]).ToList();

        Assert.Equal(CalculationStatus.Calculated, results[0].Status);
        Assert.Equal(CalculationStatus.Rejected, results[1].Status);
        Assert.Equal(IssueCodes.DuplicateVehicleId, Assert.Single(results[1].Errors).Code);
    }

    [Fact]
    public void CalculateBatch_EndlessInput_ReturnsResultsBeforeInputEnds()
    {
        var first = _calculator.CalculateBatch(EndlessRequests()).First();

        Assert.Equal(CalculationStatus.Calculated, first.Status);
    }

    [Fact]
    public void CalculateBatch_NullBatch_ThrowsBeforeEnumerating()
    {
        Assert.Throws<ArgumentNullException>(() => _calculator.CalculateBatch(null!));
    }

    [Fact]
    public void CalculateBatch_NullItem_ThrowsArgumentException()
    {
        var results = _calculator.CalculateBatch([Car(FirstVehicle), null!]);

        Assert.Throws<ArgumentException>(() => results.ToList());
    }

    private static VehicleTollRequest Car(string vehicleId) => new(vehicleId, VehicleType.Car, [RushHourPass]);

    private static IEnumerable<VehicleTollRequest> EndlessRequests()
    {
        for (var i = 0; ; i++)
        {
            yield return Car($"{FirstVehicle}-{i}");
        }
    }

    // Stands in for a bug or a broken data source behind the list.
    private sealed class ThrowingPasses : IReadOnlyList<DateTimeOffset>
    {
        public int Count => throw new InvalidOperationException("The data source failed.");

        public DateTimeOffset this[int index] => throw new InvalidOperationException("The data source failed.");

        public IEnumerator<DateTimeOffset> GetEnumerator() => throw new InvalidOperationException("The data source failed.");

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
