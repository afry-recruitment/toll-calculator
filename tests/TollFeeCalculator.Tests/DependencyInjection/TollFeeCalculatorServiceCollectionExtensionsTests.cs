using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using TollFeeCalculator.Configuration;
using TollFeeCalculator.Tests.Configuration;

namespace TollFeeCalculator.Tests.DependencyInjection;

public sealed class TollFeeCalculatorServiceCollectionExtensionsTests
{
    private const string InvalidDailyMaxFee = "0";

    [Fact]
    public void AddTollFeeCalculator_ShippedConfiguration_ResolvesOneSharedCalculator()
    {
        using var provider = Provider(ShippedOptions.Configuration());

        Assert.Same(provider.GetRequiredService<TollCalculator>(), provider.GetRequiredService<TollCalculator>());
    }

    [Fact]
    public void AddTollFeeCalculator_InvalidOptions_FailsStartupValidation()
    {
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(ShippedOptions.Configuration())
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{TollFeeOptions.SectionName}:{nameof(TollFeeOptions.DailyMaxFee)}"] = InvalidDailyMaxFee,
            })
            .Build();
        using var provider = Provider(configuration);

        var exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IStartupValidator>().Validate());

        Assert.Contains(nameof(TollFeeOptions.DailyMaxFee), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AddTollFeeCalculator_TimeProviderAlreadyRegistered_KeepsIt()
    {
        var fakeTime = new FakeTimeProvider();
        var services = new ServiceCollection().AddSingleton<TimeProvider>(fakeTime);

        using var provider = services.AddTollFeeCalculator(ShippedOptions.Configuration()).BuildServiceProvider();

        Assert.Same(fakeTime, provider.GetRequiredService<TimeProvider>());
    }

    [Fact]
    public void AddTollFeeCalculator_NullConfiguration_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new ServiceCollection().AddTollFeeCalculator(null!));
    }

    private static ServiceProvider Provider(IConfiguration configuration) =>
        new ServiceCollection().AddTollFeeCalculator(configuration).BuildServiceProvider();
}
