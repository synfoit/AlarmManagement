
namespace AlarmManagementAPI.Configuration
{
    public class KeepActiveService : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                // Your background logic here
               // await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken); // Delay to avoid excessive CPU usage
            }
        }
    }
}
