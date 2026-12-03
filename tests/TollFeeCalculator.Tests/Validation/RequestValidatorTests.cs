using System.Globalization;
using Microsoft.Extensions.Time.Testing;
using TollFeeCalculator.Configuration;
using TollFeeCalculator.Rules;
using TollFeeCalculator.Tests.Configuration;
using TollFeeCalculator.Validation;

namespace TollFeeCalculator.Tests.Validation;

public sealed class RequestValidatorTests
{
    private const string VehicleId = "ABC123";
    private const int UndefinedVehicleType = 99;
    private const int SmallLimit = 2;

    private static readonly DateTimeOffset Now = Parse("2026-03-09T12:00:00Z");
    private static readonly DateTimeOffset Morning = Parse("2026-03-02T07:30:00+01:00");
    private static readonly DateTimeOffset Afternoon = Parse("2026-03-02T16:00:00+01:00");

    private readonly FakeTimeProvider _time = new(Now);

    [Fact]
    public void Validate_ValidRequest_HasNoErrorsOrWarnings()
    {
        var result = Validator().Validate(Request([Morning, Afternoon]));

        Assert.True(result.IsValid);
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void Validate_UnsortedPasses_HasNoWarning()
    {
        var result = Validator().Validate(Request([Afternoon, Morning]));

        Assert.True(result.IsValid);
        Assert.Empty(result.Warnings);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Validate_MissingVehicleId_ReturnsError(string? vehicleId)
    {
        var request = Request([Morning]) with { VehicleId = vehicleId! };

        AssertSingleError(Validator().Validate(request), IssueCodes.MissingVehicleId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(UndefinedVehicleType)]
    public void Validate_UndefinedVehicleType_ReturnsError(int vehicleType)
    {
        var request = Request([Morning]) with { VehicleType = (VehicleType)vehicleType };

        AssertSingleError(Validator().Validate(request), IssueCodes.UndefinedVehicleType);
    }

    [Fact]
    public void Validate_PassWithoutTimestamp_ReturnsError()
    {
        AssertSingleError(Validator().Validate(Request([Morning, default])), IssueCodes.DefaultTimestamp);
    }

    [Fact]
    public void Validate_PassBeyondClockSkew_ReturnsError()
    {
        var tooLate = Now.AddMinutes(ValidOptions.AllowedClockSkewMinutes).AddSeconds(1);

        AssertSingleError(Validator().Validate(Request([Morning, tooLate])), IssueCodes.FutureTimestamp);
    }

    [Fact]
    public void Validate_PassAtClockSkewLimit_IsValid()
    {
        var atLimit = Now.AddMinutes(ValidOptions.AllowedClockSkewMinutes);

        Assert.True(Validator().Validate(Request([Morning, atLimit])).IsValid);
    }

    [Fact]
    public void Validate_MorePassesThanAllowed_ReturnsError()
    {
        var validator = Validator(limits => limits with { MaxPassesPerVehicle = SmallLimit });

        var result = validator.Validate(Request([Morning, Morning.AddHours(1), Afternoon]));

        AssertSingleError(result, IssueCodes.TooManyPasses);
    }

    [Fact]
    public void Validate_MorePassesThanAllowed_SkipsChecksOfEachPass()
    {
        var validator = Validator(limits => limits with { MaxPassesPerVehicle = SmallLimit });
        var request = Request([default, default, Now.AddDays(1)]) with { VehicleId = string.Empty };

        var result = validator.Validate(request);

        Assert.Equal([IssueCodes.MissingVehicleId, IssueCodes.TooManyPasses], result.Errors.Select(error => error.Code));
    }

    [Fact]
    public void Validate_PassesCoverMoreDaysThanAllowed_ReturnsError()
    {
        var validator = Validator(limits => limits with { MaxPeriodDays = SmallLimit });

        var result = validator.Validate(Request([Morning, Morning.AddDays(SmallLimit)]));

        AssertSingleError(result, IssueCodes.PeriodTooLong);
    }

    [Fact]
    public void Validate_PassesCoverExactlyMaxDays_IsValid()
    {
        var validator = Validator(limits => limits with { MaxPeriodDays = SmallLimit });

        Assert.True(validator.Validate(Request([Morning, Morning.AddDays(SmallLimit - 1)])).IsValid);
    }

    [Fact]
    public void Validate_SeveralProblems_ReturnsEveryError()
    {
        var request = new VehicleTollRequest(string.Empty, (VehicleType)UndefinedVehicleType, [default, Now.AddDays(1)]);

        var result = Validator().Validate(request);

        Assert.Equal(
            [IssueCodes.MissingVehicleId, IssueCodes.UndefinedVehicleType, IssueCodes.DefaultTimestamp, IssueCodes.FutureTimestamp],
            result.Errors.Select(error => error.Code));
    }

    [Fact]
    public void Validate_SameMomentSentTwice_ReturnsWarning()
    {
        var sameMomentOtherOffset = Morning.ToOffset(TimeSpan.Zero);

        var result = Validator().Validate(Request([Morning, sameMomentOtherOffset]));

        Assert.True(result.IsValid);
        Assert.Equal(IssueCodes.DuplicatePasses, Assert.Single(result.Warnings).Code);
    }

    [Fact]
    public void Validate_NullRequest_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Validator().Validate(null!));
    }

    [Fact]
    public void Validate_NullPasses_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Validator().Validate(Request(null!)));
    }

    private RequestValidator Validator(Func<LimitOptions, LimitOptions>? changeLimits = null)
    {
        var limits = ValidOptions.Create().Limits;
        return new RequestValidator(
            changeLimits?.Invoke(limits) ?? limits,
            new TollTimeZone(ValidOptions.TimeZone),
            _time);
    }

    private static VehicleTollRequest Request(IReadOnlyList<DateTimeOffset> passes) =>
        new(VehicleId, VehicleType.Car, passes);

    private static void AssertSingleError(RequestValidationResult result, string expectedCode) =>
        Assert.Equal(expectedCode, Assert.Single(result.Errors).Code);

    private static DateTimeOffset Parse(string value) =>
        DateTimeOffset.Parse(value, CultureInfo.InvariantCulture);
}
