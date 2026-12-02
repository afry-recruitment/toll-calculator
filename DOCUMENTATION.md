# Toll Fee Calculator — Documentation

## Overview

A C# (.NET 10) implementation of the Toll Fee Calculator that computes the daily toll fee for a vehicle based on pass timestamps, time-of-day rates, the 60-minute single-charge rule, the 60 SEK daily cap, toll-free vehicles, weekends, and Swedish public holidays.

## Project Structure

```text
.
├── TollCalculator.sln
├── TollCalculator.csproj
├── Program.cs                  # Simple CLI runner with sample timestamps
├── TollCalculator.cs           # Core toll fee calculation logic
├── HolidayCalculator.cs        # Swedish holiday lookup (API + offline fallback)
├── models/
│   ├── Vehicle.cs              # IVehicle interface (IsTollFree, GetVehicleType)
│   ├── Car.cs                  # Tollable vehicle implementation
│   ├── Motorbike.cs            # Toll-free vehicle implementation
│   ├── Tractor.cs              # Toll-free vehicle implementation
│   ├── Emergency.cs            # Toll-free vehicle implementation
│   ├── Diplomat.cs             # Toll-free vehicle implementation
│   ├── Foreign.cs              # Toll-free vehicle implementation
│   ├── Military.cs             # Toll-free vehicle implementation
│   └── Holiday.cs              # Holiday date record
└── TollCalculator.Tests/
    ├── TollCalculator.Tests.csproj
    └── TollCalculatorTests.cs  # xUnit test suite
```

## Running & Testing

```bash
# Run the sample console application
dotnet run

# Run the unit test suite
dotnet test
```

---

## Core Components & Functions

### `TollCalculator` (`TollCalculator.cs`)

Calculates the total toll fee for a single day's vehicle passes and caches holiday data per year.

- **`public async Task<int> GetTollFeeAsync(IVehicle vehicle, DateTime[] dates)`**
  - Validates inputs: returns `0` if `dates` is `null`/empty, `vehicle` is `null`, or `vehicle.IsTollFree` is `true`.
  - Throws `ArgumentException` if `dates` contains timestamps from more than one calendar day.
  - Lazily loads and caches Swedish holidays for the relevant year via `HolidayCalculator.GetHolidaysAsync`.
  - Returns `0` immediately if the date falls on a weekend or holiday.
  - Sorts timestamps chronologically and applies the **60-minute rule**: passes within 60 minutes (`<= 60` min) of the first paid pass in an interval are charged only the highest fee in that interval. Zero-fee passes do not start a billing interval.
  - Caps the total daily fee at **60 SEK**.

- **`private int GetTollFee(DateTime date)`**
  - Maps a pass timestamp to its single-pass toll fee:

    | Time of Day | Fee (SEK) |
    | --- | ---: |
    | 06:00 – 06:29 | 8 |
    | 06:30 – 06:59 | 13 |
    | 07:00 – 07:59 | 18 |
    | 08:00 – 08:29 | 13 |
    | 08:30 – 14:59 | 8 |
    | 15:00 – 15:29 | 13 |
    | 15:30 – 16:59 | 18 |
    | 17:00 – 17:59 | 13 |
    | 18:00 – 18:29 | 8 |
    | 18:30 – 05:59 | 0 |

- **`private bool IsTollFreeDate(DateTime date)`**
  - Returns `true` if `date` is a Saturday, Sunday, or matches any date in the cached `_holidays` array.

---

### `HolidayCalculator` (`HolidayCalculator.cs`)

Provides Swedish public holidays for any given year.

- **`public static async Task<Holiday[]> GetHolidaysAsync(int year)`**
  - Fetches Swedish holidays from the Nager.Date API (`https://nagerholidays.com/api/v4/Holidays/SE/{year}`) using a shared static `HttpClient` with a 5-second timeout.
  - Falls back to `GetSwedishHolidaysFallback(year)` if the API request fails or returns `null`.

- **`private static Holiday[] GetSwedishHolidaysFallback(int year)`**
  - Computes fixed and movable Swedish holidays offline (New Year's Day, Epiphany, Good Friday, Easter Sunday/Monday, May 1, Ascension Day, Pentecost, National Day, Midsummer Eve/Day, All Saints' Day, Christmas Eve/Day/Boxing Day, New Year's Eve).

- **`private static DateOnly GetEasterSunday(int year)`**
  - Computes Easter Sunday for a given year using the Anonymous Gregorian (Meeus/Jones/Butcher) algorithm.

- **`private static DateOnly GetNextOrSameDayOfWeek(DateOnly startDate, DayOfWeek targetDay)`**
  - Finds the first date on or after `startDate` matching `targetDay` (used to calculate Midsummer Eve and All Saints' Day).

---

### Models (`models/`)

- **`IVehicle`** — Interface defining `bool IsTollFree { get; }` and `string GetVehicleType()`.
- **`Car`** — Implements `IVehicle` with `IsTollFree => false`.
- **`Motorbike`**, **`Tractor`**, **`Emergency`**, **`Diplomat`**, **`Foreign`**, **`Military`** — Implement `IVehicle` with `IsTollFree => true`.
- **`Holiday`** — `record Holiday(DateOnly Date)` representing a holiday date.

---

### Tests (`TollCalculator.Tests/TollCalculatorTests.cs`)

An xUnit suite covering:
- All time-of-day fee brackets and exact minute boundaries
- The 60-minute single-charge window (multiple passes, exact 60-min vs. 61-min boundary, unsorted timestamps, and free passes before paid passes)
- The 60 SEK daily cap
- Toll-free vehicles, weekends, and Swedish holidays
- `null`/empty inputs and multi-day validation (`ArgumentException`)

---

## Johan's addition

I use AI as a companion while coding. Therefore, if I add something, I want to be sure that I understand the logic behind it and can be held responsible for the outcome.

There where a lot of smaller bugs that I took care of, as well as setting up an xUnit test suite for the project in the end. 

The sections that were made with AI assistance are:

- xUnit tests
- Boilerplate code (the section inside main for now in Program.cs)
- Holiday calculator part (I'm not that smart, but I do love it!)
- Smaller cleanup at the end, making sure that I have not missed anything specific
- This DOCUMENTATION.md file (Everything that is not under `Johan's addition`)

However, I do go through the code, as well as any possible "fix" afterwards, to make sure what it's supposed to do and how it all functions.

Thank you for the opportunity! :)