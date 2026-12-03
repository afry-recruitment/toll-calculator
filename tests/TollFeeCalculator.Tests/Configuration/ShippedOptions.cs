using Microsoft.Extensions.Configuration;
using TollFeeCalculator.Configuration;

namespace TollFeeCalculator.Tests.Configuration;

// Loads the appsettings.json that ships with the console app.
internal static class ShippedOptions
{
    private const string AppSettingsFile = "appsettings.json";

    public static TollFeeOptions Load()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile(AppSettingsFile, optional: false)
            .Build();

        return Bind(configuration)
            ?? throw new InvalidOperationException($"{AppSettingsFile} has no {TollFeeOptions.SectionName} section.");
    }

    // Without ErrorOnUnknownConfiguration the binder silently skips misspelled keys and
    // unknown values. The app must bind the same way.
    public static TollFeeOptions? Bind(IConfiguration configuration) =>
        configuration
            .GetSection(TollFeeOptions.SectionName)
            .Get<TollFeeOptions>(binder => binder.ErrorOnUnknownConfiguration = true);
}

// Fees in the shipped appsettings.json, in SEK.
internal static class ShippedFees
{
    public const int None = 0;
    public const int Low = 8;
    public const int Medium = 13;
    public const int High = 18;
    public const int DailyMax = 60;
}
