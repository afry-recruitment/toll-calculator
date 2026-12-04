# Toll fee calculator

A .NET 10 library that calculates congestion tax per vehicle, usually the monthly total for many
vehicles in one batch. It stores nothing. The caller fetches the passes, calls the calculator, and
stores or bills the results.

The original code charged the wrong amounts in most realistic cases. The bugs and how they were
proven are described in the pull request.

## Build, test and run

Needs the .NET 10 SDK.

```sh
dotnet build
dotnet test
dotnet run --project src/TollFeeCalculator.ConsoleApp
```

The console app is a sample host. It shows how an application wires up the library: it reads
`appsettings.json` (validated at startup) and `sample-passes.json`, runs them as a batch and
prints each vehicle's result.

### Package

The library is the deliverable. CI builds it as a versioned NuGet package with symbols
(`dotnet pack src/TollFeeCalculator`) and keeps it as a build artifact. It stays at `0.x` until
the open rules below are confirmed.

### Using the library

```csharp
// With dependency injection
services.AddTollFeeCalculator(configuration);

// Or without
var calculator = new TollCalculator(options, TimeProvider.System);

foreach (var result in calculator.CalculateBatch(requests))
{
    // result.Status, result.TotalFee, result.Days, result.Errors, result.Warnings
}
```

- `CalculateDay`: one vehicle, one local day.
- `CalculatePeriod`: one vehicle, any number of days, e.g. a month.
- `CalculateBatch`: many vehicles, one at a time.

The calculator is thread-safe, so register it once and share it.

## Configuration

Everything is in the `TollFee` section of `appsettings.json` and can be overridden like any .NET
configuration, e.g. with the environment variable `TollFee__DailyMaxFee=60`.

| Setting | Meaning |
|---|---|
| `TimeZone` | Time zone for fee times and dates, e.g. `Europe/Stockholm`. |
| `DailyMaxFee` | Most a vehicle pays per local calendar day, in SEK. |
| `SingleChargeWindowMinutes` | Passes within this many minutes of a window's first charged pass are charged once, at the highest fee. |
| `FeeSchedule` | Fee per time range. `From` is included, `Until` is not. Times outside all ranges are free. |
| `TollFreeVehicleTypes` | Vehicle types that never pay. |
| `TollFreeDates:DayBeforePublicHoliday` | Whether the day before a public holiday is free. |
| `TollFreeDates:TollFreeMonths` | Months that are free. |
| `TollFreeDates:AdditionalDates` | Extra free dates, e.g. `"2026-12-27"`. |
| `Limits:MaxPassesPerVehicle` | Requests with more passes are rejected. |
| `Limits:MaxPeriodDays` | Requests covering more days are rejected. |
| `Limits:AllowedClockSkewMinutes` | How far into the future a pass may be before it's rejected. |

Weekends and Swedish public holidays are always free, calculated for any year.

The configuration is checked at startup. Invalid values, misspelled keys and unknown vehicle types
stop the app with a clear message instead of charging wrong amounts.

## Design decisions

- **Stateless library.** No I/O or storage. The same input always gives the same result, apart
  from the check for passes in the future, so it's safe to recalculate.
- **Streaming batch.** One vehicle at a time. Memory grows only with the number of vehicle ids
  (kept to catch duplicates), not with the passes. The caller can scale out across threads or
  machines.
- **Results explain themselves.** Each result has the fee per day, which passes were charged
  together, and why a day was free.
- **`DateTimeOffset` in, converted to local time.** No ambiguity around daylight saving changes.
- **Errors are results.** Bad data rejects that vehicle with every reason and no partial total. A
  bug for one vehicle doesn't stop the batch. Only null arguments throw.
- **No retries.** The calculation is pure, so retries belong around the caller's I/O.
- **No magic numbers.** All business values and input limits are configuration.

## Breaking changes

The old `GetTollFee(Vehicle, DateTime[])` API and the `Vehicle`, `Car` and `Motorbike` classes
are removed. The old API returned wrong amounts in most realistic cases, so keeping its
signature would have silently changed results for existing callers. Callers move to
`CalculateDay` or `CalculatePeriod`, which take `DateTimeOffset` and return a breakdown. This is
one reason the package is at `0.x`.

## Assumptions – to be confirmed before production

Where the requirements are silent or the original code disagrees with them, this is what the
calculator does now. Each item needs a decision from the city.

| # | Topic | Original code | What we do now | To confirm |
|---|---|---|---|---|
| 1 | Day before a public holiday | Free (2013 list) | Free, configurable. This also makes Jan 5 and the Friday before a Saturday holiday free. | Should it be free? |
| 2 | July | Whole month free | Free, configurable | Should it be free? |
| 3 | Holidays | Only 2013 | Swedish public holidays for any year | Which days count? |
| 4 | Holiday eves | Free (as day before a holiday) | Midsummer Eve, Christmas Eve and New Year's Eve are always free | Confirm. |
| 5 | Fee times and amounts | Specific time ranges | Same ranges, configurable | Confirm ranges and amounts. |
| 6 | 09:00–14:29 | Partly 0 SEK (bug) | 8 SEK | Confirm 8 SEK was intended. |
| 7 | Toll-free vehicles | Motorbike, Tractor, Emergency, Diplomat, Foreign, Military | Same, configurable | Confirm the list. |
| 8 | "Charged once an hour" | Meant 60 min from first pass (buggy) | Fixed 60-minute window from the first charged pass | Fixed window, or something else? |
| 9 | Free passes and windows | A free first pass opened the window | A free pass (e.g. 05:50) doesn't open a window | Confirm. |
| 10 | Daily max | No check that passes are on one day | 60 SEK per local calendar day | Confirm per calendar day. |
| 11 | Monthly or yearly cap | None | None | Is there one? |
| 12 | Time zone | `DateTime` as given | `DateTimeOffset`, converted to Stockholm time | Confirm the source data format. |
| 13 | Fee changes during a period | Not handled | One fee schedule per calculation | Do rules need start dates? |
| 14 | Vehicle type changing mid-period | Not handled | One type per calculation | Can it change? |
| 15 | Invalid data | Crashes or charges silently | Whole vehicle rejected with reasons | Confirm rejecting rather than skipping bad passes. |
| 16 | Same pass sent twice | Not handled | Charged once, with a warning | Confirm. |
| 17 | Same vehicle in several calls | Not handled | Rejected if repeated in one batch. Across calls, the caller owns the totals. | Confirm the caller owns this. |
| 18 | Currency | `int` | Whole SEK | Will öre ever be needed? |
| 19 | Fees around midnight | Free after 18:30 | A fee range can't run to or past midnight | Will one ever need to? |

**Personal data:** use a pseudonymous vehicle id rather than the registration number. The
calculator never logs vehicle ids or passes, only the batch position of a vehicle that failed.

## Next steps

- A web API or queue worker in front of the library, with retries and monitoring there. That
  service is what gets a Docker image and a deployment pipeline.
- Publish the package to a NuGet feed from CI.
- Fee schedules with start dates, so recalculating an old period uses the rules that applied then.
- A benchmark to put numbers on throughput.
- Several cities or zones as named configuration sections.

---

## Original assignment

### Background
Our city has decided to implement toll fees in order to reduce traffic congestion during rush hours.
This is the current draft of requirements:

* Fees will differ between 8 SEK and 18 SEK, depending on the time of day
* Rush-hour traffic will render the highest fee
* The maximum fee for one day is 60 SEK
* A vehicle should only be charged once an hour
  * In the case of multiple fees in the same hour period, the highest one applies.
* Some vehicle types are fee-free
* Weekends and holidays are fee-free

### Your assignment
The last city-developer quit recently, claiming that this solution is production-ready.
You are now the new developer for our city - congratulations!

Your job is to deliver the code and from now on, you are the responsible go-to-person for this solution. This is a solution you will have to put your name on.
