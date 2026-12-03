using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using TollFeeCalculator.Configuration;

namespace TollFeeCalculator.Tests.Configuration;

// Checks the appsettings.json that ships with the console app.
public sealed class ShippedConfigurationTests
{
    private const string StockholmTimeZone = "Europe/Stockholm";
    private const int July = 7;

    [Fact]
    public void Load_ShippedAppSettings_PassesValidation()
    {
        var options = ShippedOptions.Load();

        var result = new TollFeeOptionsValidator().Validate(Options.DefaultName, options);

        Assert.True(result.Succeeded, result.FailureMessage);
    }

    [Fact]
    public void Load_ShippedAppSettings_BindsTimesEnumsAndNestedSections()
    {
        var options = ShippedOptions.Load();

        Assert.Equal(StockholmTimeZone, options.TimeZone);
        Assert.Equal(TimeOnly.Parse("06:00", CultureInfo.InvariantCulture), options.FeeSchedule[0].From);
        Assert.Equal(TimeOnly.Parse("18:30", CultureInfo.InvariantCulture), options.FeeSchedule[^1].Until);
        Assert.Equal(
            [
                VehicleType.Motorbike,
                VehicleType.Tractor,
                VehicleType.Emergency,
                VehicleType.Diplomat,
                VehicleType.Foreign,
                VehicleType.Military,
            ],
            options.TollFreeVehicleTypes);
        Assert.True(options.TollFreeDates.DayBeforePublicHoliday);
        Assert.Equal([July], options.TollFreeDates.TollFreeMonths);
        Assert.True(options.Limits.MaxPassesPerVehicle > 0);
    }

    [Fact]
    public void Bind_UnknownVehicleTypeName_Throws()
    {
        var configuration = InMemoryConfiguration("TollFreeVehicleTypes:0", "Bus");

        Assert.Throws<InvalidOperationException>(() => ShippedOptions.Bind(configuration));
    }

    [Fact]
    public void Bind_MisspelledKey_Throws()
    {
        var configuration = InMemoryConfiguration("DailyMaxFe", "60");

        Assert.Throws<InvalidOperationException>(() => ShippedOptions.Bind(configuration));
    }

    private static IConfiguration InMemoryConfiguration(string key, string value) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{TollFeeOptions.SectionName}:{key}"] = value,
            })
            .Build();
}
