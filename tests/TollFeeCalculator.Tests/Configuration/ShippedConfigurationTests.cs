using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using TollFeeCalculator.Configuration;

namespace TollFeeCalculator.Tests.Configuration;

// Checks the appsettings.json that ships with the console app.
public sealed class ShippedConfigurationTests
{
    private const string AppSettingsFile = "appsettings.json";
    private const string StockholmTimeZone = "Europe/Stockholm";
    private const int July = 7;

    [Fact]
    public void Load_ShippedAppSettings_PassesValidation()
    {
        var options = LoadShippedOptions();

        var result = new TollFeeOptionsValidator().Validate(Options.DefaultName, options);

        Assert.True(result.Succeeded, result.FailureMessage);
    }

    [Fact]
    public void Load_ShippedAppSettings_BindsTimesEnumsAndNestedSections()
    {
        var options = LoadShippedOptions();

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

        Assert.Throws<InvalidOperationException>(() => Bind(configuration));
    }

    [Fact]
    public void Bind_MisspelledKey_Throws()
    {
        var configuration = InMemoryConfiguration("DailyMaxFe", "60");

        Assert.Throws<InvalidOperationException>(() => Bind(configuration));
    }

    private static TollFeeOptions LoadShippedOptions()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile(AppSettingsFile, optional: false)
            .Build();

        var options = Bind(configuration);

        Assert.NotNull(options);
        return options;
    }

    // Without ErrorOnUnknownConfiguration the binder silently skips misspelled keys and
    // unknown values. The app must bind the same way.
    private static TollFeeOptions? Bind(IConfiguration configuration) =>
        configuration
            .GetSection(TollFeeOptions.SectionName)
            .Get<TollFeeOptions>(binder => binder.ErrorOnUnknownConfiguration = true);

    private static IConfiguration InMemoryConfiguration(string key, string value) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{TollFeeOptions.SectionName}:{key}"] = value,
            })
            .Build();
}
