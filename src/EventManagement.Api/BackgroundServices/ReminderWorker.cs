using EventManagement.Application.Services;

namespace EventManagement.Api.BackgroundServices;

/// <summary>Every 15 minutes creates "event starts within 24h" reminders for confirmed bookings.</summary>
public class ReminderWorker(IServiceScopeFactory scopes, ILogger<ReminderWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var sent = await scope.ServiceProvider.GetRequiredService<INotificationService>()
                    .SendDueRemindersAsync(stoppingToken);
                if (sent > 0) logger.LogInformation("Sent {Count} event reminders", sent);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Reminder run failed");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
