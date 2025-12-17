using System;
using System.Configuration;
using DatabaseInfoService.Hosting;
using DatabaseInfoService.Infrastructure;

namespace DatabaseInfoService
{
    internal static class Program
    {
        private const int DefaultIdleMinutes = 10;

        private static void Main(string[] args)
        {
            var baseAddress = ConfigurationManager.AppSettings["ServiceBaseAddress"] ?? "http://localhost:5005";
            var idleTimeoutMinutes = ParseIdleTimeout(ConfigurationManager.AppSettings["ConnectionIdleTimeoutMinutes"]);

            using (var connectionManager = new ConnectionManager(TimeSpan.FromMinutes(idleTimeoutMinutes)))
            using (var host = new HttpServiceHost(baseAddress, connectionManager))
            {
                host.StartAsync().GetAwaiter().GetResult();
                Console.WriteLine($"Database info service is running at {baseAddress}.");
                Console.WriteLine("Available endpoints:");
                Console.WriteLine(" POST /api/connection/open");
                Console.WriteLine(" GET  /api/connection/version");
                Console.WriteLine(" POST /api/connection/close");
                Console.WriteLine();
                Console.WriteLine("Press ENTER to stop the service...");
                Console.ReadLine();
            }
        }

        private static int ParseIdleTimeout(string rawValue)
        {
            if (int.TryParse(rawValue, out var minutes) && minutes > 0)
            {
                return minutes;
            }

            return DefaultIdleMinutes;
        }
    }
}
