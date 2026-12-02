
namespace TollFeeCalculator
{
    public class TollCalculator
    {
        private Holiday[] _holidays { get; set; } = null!;
        private int _currentYear { get;set; } = 0;

        /// <summary> Calculate the total toll fee for one day </summary>
        /// <param name="vehicle"> The vehicle </param>
        /// <param name="dates"> Date and time of all passes on one day </param>
        /// <returns> The total toll fee for that day </returns>
        public async Task<int> GetTollFeeAsync(IVehicle vehicle, DateTime[] dates)
        {
            //Making sure that we actually have data to work with, otherwise return 0.
            if(dates == null || dates.Length <= 0 || vehicle == null || vehicle.IsTollFree) return 0; 
            //Make sure that all dates corresponds to same day of the year. Otherwise throw an exception.
            if(dates.Any(d => d.Date != dates[0].Date)) throw new ArgumentException("The date array must only contain objects for one day");
            
            //Making sure that the current holidays are avaliable for check.
            if(_holidays == null || dates[0].Year != _currentYear) 
            {
                _currentYear = dates[0].Year;
                _holidays = await HolidayCalculator.GetHolidaysAsync(_currentYear);
            }

            if (IsTollFreeDate(dates[0])) return 0;

            dates = dates.Order().ToArray();
            DateTime? intervalStart = null;


            //Making sure to return 0 if it is a holiday         

            int totalFee = 0;
            int tempFee = 0;

            foreach (DateTime date in dates)
            {
                int nextFee = GetTollFee(date);
                if (nextFee == 0) continue;
                
                if (intervalStart is null || (date - intervalStart.Value).TotalMinutes > 60)
                {
                    intervalStart = date;
                    tempFee = nextFee;
                    totalFee += nextFee;
                }
                else if (nextFee > tempFee)
                {
                    totalFee = totalFee - tempFee + nextFee;
                    tempFee = nextFee;
                }

            }
            if (totalFee > 60) totalFee = 60;
            return totalFee;
        }
        /// <summary>
        /// Returns specific toll fee for time and date.
        /// </summary>
        /// <param name="date">The date in focus</param>
        ///  <returns>
        /// Between 06:00 - 06:30 ->  8 <br/>
        /// Between 06:30 - 07:00 -> 13 <br/>
        /// Between 07:00 - 08:00 -> 18 <br/>
        /// Between 08:00 - 08:30 -> 13 <br/>
        /// Between 08:30 - 15:00 ->  8 <br/>
        /// Between 15:00 - 15:30 -> 13 <br/>
        /// Between 15:30 - 17:00 -> 18 <br/>
        /// Between 17:00 - 18:00 -> 13 <br/>
        /// Between 18:00 - 18:30 ->  8 <br/>
        /// </returns>
        private int GetTollFee(DateTime date)
        {
            int hour = date.Hour;
            int minute = date.Minute;

            if (hour == 6 && minute <= 29) return 8;
            else if (hour == 6  && minute >= 30) return 13;
            else if (hour == 7) return 18;
            else if (hour == 8  && minute <= 29) return 13;
            else if (hour >= 8  && hour <= 14) return 8;
            else if (hour == 15 && minute <= 29) return 13;
            else if (hour >= 15 && hour <= 16) return 18;
            else if (hour == 17) return 13;
            else if (hour == 18 && minute <= 29) return 8;
            else return 0;
        }
        /// <summary>
        /// Check if the specific date is tollfree
        /// </summary>
        /// <param name="date">Specific date</param>
        /// <returns>True IF the date is tollfree</returns>
        private bool IsTollFreeDate(DateTime date)
        {
             return date.DayOfWeek == DayOfWeek.Saturday || 
                    date.DayOfWeek == DayOfWeek.Sunday ||
                    _holidays.Any(d => DateOnly.FromDateTime(date) == d.Date);
        }
    }
}