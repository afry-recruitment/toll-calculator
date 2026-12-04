using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TollFeeCalculator;
using TollFeeCalculator.Configuration;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Registers the toll fee calculator.</summary>
public static class TollFeeCalculatorServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="TollCalculator"/> as a singleton, with options from the "TollFee" section.
    /// Invalid options stop the app at startup.
    /// </summary>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public static IServiceCollection AddTollFeeCalculator(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // Without this the binder silently skips misspelled keys and unknown vehicle types.
        services.AddOptions<TollFeeOptions>()
            .Bind(configuration.GetSection(TollFeeOptions.SectionName), binder => binder.ErrorOnUnknownConfiguration = true)
            .ValidateOnStart();

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<TollFeeOptions>, TollFeeOptionsValidator>());
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton(provider => new TollCalculator(
            provider.GetRequiredService<IOptions<TollFeeOptions>>().Value,
            provider.GetRequiredService<TimeProvider>(),
            provider.GetService<ILogger<TollCalculator>>()));

        return services;
    }
}
