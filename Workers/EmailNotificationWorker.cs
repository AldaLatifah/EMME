using Microsoft.EntityFrameworkCore;
using Velex.Data;
using Velex.Services.Interfaces;

namespace Velex.Workers;

public class EmailNotificationWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<EmailNotificationWorker> _logger;
    private readonly TimeSpan _interval = TimeSpan.FromMinutes(1);
    private const int BatchSize = 10;

    public EmailNotificationWorker(
        IServiceProvider serviceProvider,
        ILogger<EmailNotificationWorker> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Email Notification Worker started at: {Time}", DateTimeOffset.Now);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingNotificationsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while processing email notifications: {ErrorMessage}", ex.Message);
            }

            try
            {
                await Task.Delay(_interval, stoppingToken);
            }
            catch (TaskCanceledException)
            {
                _logger.LogInformation("Email Notification Worker is stopping due to cancellation request");
                break;
            }
        }

        _logger.LogInformation("Email Notification Worker stopped at: {Time}", DateTimeOffset.Now);
    }

    private async Task ProcessPendingNotificationsAsync(CancellationToken stoppingToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

        var pendingNotifications = await dbContext.EquipmentMappingActivityNotifications
            .Where(x => x.StatusEmail == false)
            .OrderBy(x => x.CreatedAt)
            .Take(BatchSize)
            .AsNoTracking()
            .ToListAsync(stoppingToken);

        if (pendingNotifications.Count == 0)
        {
            _logger.LogDebug("No pending email notifications found at {Time}", DateTimeOffset.Now);
            return;
        }

        _logger.LogInformation("Processing {Count} pending email notifications", pendingNotifications.Count);

        var successCount = 0;
        var failureCount = 0;

        foreach (var notification in pendingNotifications)
        {
            if (stoppingToken.IsCancellationRequested)
            {
                _logger.LogWarning("Processing interrupted due to cancellation request");
                break;
            }

            try
            {
                _logger.LogDebug(
                    "Attempting to send email for notification ID {NotificationId}",
                    notification.Id
                );

                var emailSent = await emailService.SendNotificationEmailAsync(notification);

                if (emailSent)
                {
                    await UpdateNotificationStatusAsync(dbContext, notification.Id, stoppingToken);
                    successCount++;

                    _logger.LogInformation(
                        "Successfully sent and updated notification ID {NotificationId}",
                        notification.Id
                    );
                }
                else
                {
                    failureCount++;

                    _logger.LogWarning(
                        "Failed to send email for notification ID {NotificationId}. Will retry in next cycle.",
                        notification.Id
                    );
                }
            }
            catch (Exception ex)
            {
                failureCount++;

                _logger.LogError(
                    ex,
                    "Error processing notification ID {NotificationId}: {ErrorMessage}",
                    notification.Id,
                    ex.Message
                );
            }
        }

        _logger.LogInformation(
            "Email notification batch completed. Success: {SuccessCount}, Failed: {FailureCount}",
            successCount,
            failureCount
        );
    }

    private async Task UpdateNotificationStatusAsync(
        AppDbContext dbContext,
        long notificationId,
        CancellationToken stoppingToken)
    {
        var notification = await dbContext.EquipmentMappingActivityNotifications
            .FirstOrDefaultAsync(x => x.Id == notificationId, stoppingToken);

        if (notification == null)
        {
            _logger.LogWarning(
                "Notification ID {NotificationId} not found when attempting to update status",
                notificationId
            );
            return;
        }

        if (notification.StatusEmail)
        {
            _logger.LogWarning(
                "Notification ID {NotificationId} already marked as sent. Skipping update to prevent double processing.",
                notificationId
            );
            return;
        }

        notification.StatusEmail = true;
        notification.UpdatedAt = DateTime.Now;

        await dbContext.SaveChangesAsync(stoppingToken);

        _logger.LogDebug(
            "Updated StatusEmail to true for notification ID {NotificationId}",
            notificationId
        );
    }

    public override async Task StopAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Email Notification Worker is stopping gracefully...");
        await base.StopAsync(stoppingToken);
    }
}
