using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TollFeeCalculator;

const string SamplePassesFile = "sample-passes.json";

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
});
builder.Services.AddTollFeeCalculator(builder.Configuration);

using var host = builder.Build();

// Runs the options validation, so a bad appsettings.json stops the app here.
await host.StartAsync();

var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
await using var samples = File.OpenRead(Path.Combine(AppContext.BaseDirectory, SamplePassesFile));
var requests = await JsonSerializer.DeserializeAsync<VehicleTollRequest[]>(samples, jsonOptions) ?? [];

var calculator = host.Services.GetRequiredService<TollCalculator>();
foreach (var result in calculator.CalculateBatch(requests))
{
    Console.WriteLine($"{result.VehicleId,-22} {result.Status,-10} {result.TotalFee,4} SEK");

    foreach (var day in result.Days)
    {
        var note = day.FreeReason?.ToString() ?? (day.CapApplied ? "daily max" : string.Empty);
        Console.WriteLine($"    {day.Date:yyyy-MM-dd} {day.Fee,4} SEK  {note}");
    }

    foreach (var issue in result.Errors.Concat(result.Warnings))
    {
        Console.WriteLine($"    {issue.Code}: {issue.Message}");
    }
}

await host.StopAsync();
