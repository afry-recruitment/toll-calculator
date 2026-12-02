
namespace TollFeeCalculator
{
    public class TollCalculator
    {
        private Holiday[] _holidays { get; set; }
        private int _currentYear { get;set; }

        public TollCalculator()
        {
            _currentYear = DateTime.Now.Year;
            _holidays = HolidayCalculator.GetHolidaysAsync(_currentYear).Result;
        }

        /// <summary> Calculate the total toll fee for one day </summary>
        /// <param name="vehicle"> The vehicle </param>
        /// <param name="dates"> Date and time of all passes on one day </param>
        /// <returns> The total toll fee for that day </returns>
        public int GetTollFee(Vehicle vehicle, DateTime[] dates)
        {
            //Depending on if the function is "up and running" constantly, there will be a check and an update of the holidays if needed.
            if(dates.First().Year != _currentYear)
            {

                _currentYear = dates.First().Year;
                _holidays = HolidayCalculator.GetHolidaysAsync(_currentYear).Result;
            }

            dates = dates.Order().ToArray();
            DateTime intervalStart = dates[0];
            if(_holidays.Any(d => DateOnly.FromDateTime(intervalStart) == d.Date)) return 0;

            int totalFee = 0;
            int tempFee = GetTollFee(intervalStart, vehicle);

            foreach (DateTime date in dates)
            {
                int nextFee = GetTollFee(date, vehicle);

                Console.Write($"{(date - intervalStart).TotalHours} - ");
                if (Math.Abs((date - intervalStart).TotalHours) < 1)
                {
                    Console.WriteLine($"{intervalStart:HH:mm:ss} | {date:HH:mm:ss} - Current fee: {totalFee} | nextFee = {nextFee} | tempFee = {tempFee} | ");
                    if (totalFee > 0) totalFee -= tempFee;
                    if (nextFee >= tempFee) tempFee = nextFee;
                    totalFee += tempFee;
                }
                else
                {
                    Console.WriteLine($"{intervalStart:HH:mm:ss} | {date:HH:mm:ss} - Current fee: {totalFee} | nextFee = {nextFee} | tempFee = {tempFee} | More than an hour passed");
                    totalFee += nextFee;
                    intervalStart = date;
                }
            }
            if (totalFee > 60) totalFee = 60;
            return totalFee;
        }

        /// <summary>
        /// Simple check if the vehicle is tollfree or not. 
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        /// <returns>True IF the vehicle is tollfree (is mentioned in the `TollFreeVehicles` enum)</returns>
        private bool IsTollFreeVehicle(Vehicle vehicle)
        {
            return vehicle != null && Enum.TryParse<TollFreeVehicles>(vehicle.GetVehicleType(), out var _);  //Just binds the value to something. As long as the value can be set, it is in the enum list.
        }

        /// <summary>
        /// Returns specific toll fee for time and date.
        /// </summary>
        /// <param name="date">The date in focus</param>
        /// <param name="vehicle">The vehicle in focus</param>
        /// <returns>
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
        private int GetTollFee(DateTime date, Vehicle vehicle)
        {
            if (IsTollFreeDate(date) || IsTollFreeVehicle(vehicle)) return 0;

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
        /// <summary>
        /// List of vehicles that are tollfree.
        /// </summary>
        private enum TollFreeVehicles
        {
            Motorbike = 0,
            Tractor = 1,
            Emergency = 2,
            Diplomat = 3,
            Foreign = 4,
            Military = 5
        }
    }
}