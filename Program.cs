namespace TollFeeCalculator
{
    public class Program
    {
        public static void Main(string[] args)
        {
            TollCalculator calc = new();

            Vehicle[] listOfVehicles =
            [
                new Car(),
            ];

            DateTime testDay = new DateTime(2026, 12, 23);
            DateTime[] timestamps = GenerateRandomTimestamps(testDay, count: 6);

            Console.WriteLine($"Testing toll fees for {testDay:yyyy-MM-dd} ({testDay.DayOfWeek})");
            Console.WriteLine("Timestamps:");
            foreach (DateTime ts in timestamps.Order())
            {
                Console.WriteLine($"  - {ts:HH:mm:ss}");
            }

            Console.WriteLine();
            foreach (Vehicle vehicle in listOfVehicles)
            {
                int fee = calc.GetTollFee(vehicle, timestamps);
                Console.WriteLine($"{vehicle.GetVehicleType()}: {fee} SEK");
            }
        }

        private static DateTime[] GenerateRandomTimestamps(DateTime day, int count)
        {
            Random random = Random.Shared;
            DateTime[] timestamps = new DateTime[count];

            for (int i = 0; i < count; i++)
            {
                int hour = random.Next(6, 19);
                int minute = random.Next(0, 60);
                int second = random.Next(0, 60);
                timestamps[i] = new DateTime(day.Year, day.Month, day.Day, hour, minute, second);
            }

            return timestamps;
        }
    }
}