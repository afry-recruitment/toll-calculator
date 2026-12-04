using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TollFeeCalculator.Configuration;

namespace TollFeeCalculator.Tests.Configuration;

// Loads the appsettings.json that ships with the console app, the same way the app does.
internal static class ShippedOptions
{
    private const string AppSettingsFile = "appsettings.json";

    public static IConfiguration Configuration() =>
        new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile(AppSettingsFile, optional: false)
            .Build();

    public static TollFeeOptions Load() => Bind(Configuration());

    public static TollFeeOptions Bind(IConfiguration configuration)
    {
        using var provider = new ServiceCollection().AddTollFeeCalculator(configuration).BuildServiceProvider();
        return provider.GetRequiredService<IOptions<TollFeeOptions>>().Value;
    }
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
