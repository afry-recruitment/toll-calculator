using System.Net.Http.Json;

namespace TollFeeCalculator
{
    public static class HolidayCalculator
    {
        private static readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromSeconds(5) };
        
        /// <summary>
        /// Gathers the holidays from Nager.Date API. (https://nagerholidays.com/)<br/>
        /// If there would be any problems with the API, then we have a backup calculator for holidays based on the setup Sweden has since 2005 and forward.
        /// </summary>
        /// <param name="year"></param>
        /// <returns>Array of swedish holidays</returns>
        public static async Task<Holiday[]> GetHolidaysAsync(int year)
        {
            try
            {
                Holiday[]? holidays = await _httpClient.GetFromJsonAsync<Holiday[]>(
                    $"https://nagerholidays.com/api/v4/Holidays/SE/{year}");
                
                if (holidays != null) return holidays;
            }
            catch (Exception e) // Mostly if there would be any error regarding HTTP connection to API.
            {
                Console.WriteLine($"Error regarding API for getting holidays, using pre-built setup for setting up swedish holidays: {e}");
            }

            return GetSwedishHolidaysFallback(year);
        }

        private static Holiday[] GetSwedishHolidaysFallback(int year)
        {
            DateOnly easterSunday = GetEasterSunday(year);
            DateOnly midsummerEve = GetNextOrSameDayOfWeek(new DateOnly(year, 6, 19), DayOfWeek.Friday);
            DateOnly allSaintsDay = GetNextOrSameDayOfWeek(new DateOnly(year, 10, 31), DayOfWeek.Saturday);

            return
            [
                new(new DateOnly(year, 1, 1)),          // New Year's Day (Nyårsdagen)
                new(new DateOnly(year, 1, 6)),          // Epiphany (Trettondedag jul)
                new(easterSunday.AddDays(-2)),          // Good Friday (Långfredagen)
                new(easterSunday),                      // Easter Sunday (Påskdagen)
                new(easterSunday.AddDays(1)),           // Easter Monday (Annandag påsk)
                new(new DateOnly(year, 5, 1)),          // International Workers' Day (Första maj)
                new(easterSunday.AddDays(39)),          // Ascension Day (Kristi himmelsfärdsdag)
                new(easterSunday.AddDays(49)),          // Pentecost (Pingstdagen)
                new(new DateOnly(year, 6, 6)),          // National Day of Sweden (Sveriges nationaldag)
                new(midsummerEve),                      // Midsummer Eve (Midsommarafton)
                new(midsummerEve.AddDays(1)),           // Midsummer Day (Midsommardagen)
                new(allSaintsDay),                      // All Saints' Day (Alla helgons dag)
                new(new DateOnly(year, 12, 24)),        // Christmas Eve (Julafton)
                new(new DateOnly(year, 12, 25)),        // Christmas Day (Juldagen)
                new(new DateOnly(year, 12, 26)),        // Boxing Day (Annandag jul)
                new(new DateOnly(year, 12, 31)),        // New Year's Eve (Nyårsafton)
            ];
        }

        //  
        /// <summary>
        /// Anonymous Gregorian algorithm (Meeus/Jones/Butcher) for calculating Easter Sunday.<br/> <br/>
        /// <i>Purely AI-generated function, I had to get this explained to me at least 3 times and make sure that it works as intended.</i>
        /// </summary>
        /// <param name="year"></param>
        /// <returns></returns>
        private static DateOnly GetEasterSunday(int year)
        {
            int a = year % 19;
            int b = year / 100;
            int c = year % 100;
            int d = b / 4;
            int e = b % 4;
            int f = (b + 8) / 25;
            int g = (b - f + 1) / 3;
            int h = (19 * a + b - d - g + 15) % 30;
            int i = c / 4;
            int k = c % 4;
            int l = (32 + 2 * e + 2 * i - h - k) % 7;
            int m = (a + 11 * h + 22 * l) / 451;
            int month = (h + l - 7 * m + 114) / 31;
            int day = ((h + l - 7 * m + 114) % 31) + 1;

            return new DateOnly(year, month, day);
        }
        /// <param name="startDate"></param>
        /// <param name="targetDay"></param>
        /// <returns>The date of the target day in week from the start date</returns>
        private static DateOnly GetNextOrSameDayOfWeek(DateOnly startDate, DayOfWeek targetDay)
        {
            int daysUntilTarget = ((int)targetDay - (int)startDate.DayOfWeek + 7) % 7;
            return startDate.AddDays(daysUntilTarget);
        }
    }

}