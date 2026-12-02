namespace TollFeeCalculator
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            TollCalculator calc = new();

            IVehicle[] vehicles =
            [
                new Car(),
            ];
            DateTime testDay = new DateTime(2026, 12, 23);
            DateTime[] timestamps = GenerateRandomTimestamps(testDay, count: 12);

            Console.WriteLine($"Testing toll fees for {testDay:yyyy-MM-dd} ({testDay.DayOfWeek})");
            Console.WriteLine("Timestamps:");

            foreach(IVehicle vehicle in vehicles)
            {
                int fee = await calc.GetTollFeeAsync(vehicle, timestamps);
                Console.WriteLine($"{vehicle.GetVehicleType()}: {fee} SEK");
            }
        }
        private static DateTime[] GenerateRandomTimestamps(DateTime day, int count)
        {
            Random random = Random.Shared;
            DateTime[] timestamps = new DateTime[count];

            for (int i = 0; i < count; i++)
            {
                int hour = random.Next(4, 19);
                int minute = random.Next(0, 60);
                int second = random.Next(0, 60);
                timestamps[i] = new DateTime(day.Year, day.Month, day.Day, hour, minute, second);
            }
            return timestamps;
        }
    }
}