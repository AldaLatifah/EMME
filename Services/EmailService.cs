using System.Net;
using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Velex.Data;
using Velex.Models;
using Velex.Services.Interfaces;

namespace Velex.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;
    private readonly AppDbContext _dbContext;

    public EmailService(IConfiguration configuration, ILogger<EmailService> logger, AppDbContext dbContext)
    {
        _configuration = configuration;
        _logger = logger;
        _dbContext = dbContext;
    }

    public async Task<bool> SendNotificationEmailAsync(EquipmentMappingActivityNotification notification)
    {
        try
        {
            var emailConfig = _configuration.GetSection("Email");
            var smtpHost = emailConfig["SmtpHost"];
            var smtpPort = emailConfig.GetValue<int>("SmtpPort");
            var smtpUsername = emailConfig["SmtpUsername"];
            var smtpPassword = emailConfig["SmtpPassword"];
            var fromEmail = emailConfig["FromEmail"];
            var fromName = emailConfig["FromName"];
            var enableSsl = emailConfig.GetValue<bool>("EnableSsl");

            if (string.IsNullOrWhiteSpace(smtpHost) || string.IsNullOrWhiteSpace(fromEmail))
            {
                _logger.LogError("Email configuration is incomplete. Please check appsettings.json");
                return false;
            }

            using var smtpClient = new SmtpClient(smtpHost, smtpPort)
            {
                Credentials = new NetworkCredential(smtpUsername, smtpPassword),
                EnableSsl = enableSsl,
                Timeout = 30000
            };

            var mailMessage = new MailMessage
            {
                From = new MailAddress(fromEmail, fromName),
                Subject = "Equipment Mapping Activity Notification",
                Body = BuildEmailBody(notification),
                IsBodyHtml = true
            };

            var recipientEmails = await GetRecipientEmailsAsync(notification.RecipientRole);
            if (recipientEmails.Count == 0)
            {
                _logger.LogWarning("No active users found for role {RecipientRole}", notification.RecipientRole);
                return false;
            }

            foreach (var email in recipientEmails)
            {
                mailMessage.To.Add(email);
            }

            await smtpClient.SendMailAsync(mailMessage);

            _logger.LogInformation(
                "Email sent successfully for notification ID {NotificationId} to {RecipientCount} recipient(s) with role {RecipientRole}",
                notification.Id,
                recipientEmails.Count,
                notification.RecipientRole
            );

            return true;
        }
        catch (SmtpException ex)
        {
            _logger.LogError(
                ex,
                "SMTP error sending email for notification ID {NotificationId}: {ErrorMessage}",
                notification.Id,
                ex.Message
            );
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Unexpected error sending email for notification ID {NotificationId}: {ErrorMessage}",
                notification.Id,
                ex.Message
            );
            return false;
        }
    }

    private string BuildEmailBody(EquipmentMappingActivityNotification notification)
    {
        return $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background-color: #4CAF50; color: white; padding: 20px; text-align: center; }}
        .content {{ background-color: #f9f9f9; padding: 20px; border: 1px solid #ddd; }}
        .footer {{ text-align: center; padding: 10px; font-size: 12px; color: #777; }}
        .message {{ background-color: white; padding: 15px; border-left: 4px solid #4CAF50; margin: 15px 0; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h2>Equipment Mapping Activity Notification</h2>
        </div>
        <div class='content'>
            <p><strong>Notification ID:</strong> {notification.Id}</p>
            <p><strong>Activity ID:</strong> {notification.EquipmentMappingActivityId}</p>
            <p><strong>Recipient Role:</strong> {notification.RecipientRoleText}</p>
            <div class='message'>
                <p><strong>Message:</strong></p>
                <p>{notification.Message}</p>
            </div>
            <p><strong>Date:</strong> {notification.CreatedAt:yyyy-MM-dd HH:mm:ss}</p>
        </div>
        <div class='footer'>
            <p>This is an automated notification from the Equipment Mapping System.</p>
            <p>Please do not reply to this email.</p>
        </div>
    </div>
</body>
</html>";
    }

    private async Task<List<string>> GetRecipientEmailsAsync(int recipientRole)
    {
        try
        {
            var users = await _dbContext.Users
                .Where(u => u.Role == recipientRole && u.Status == true)
                .Select(u => u.Email)
                .ToListAsync();

            if (users.Count == 0)
            {
                _logger.LogWarning(
                    "No active users found with role {RecipientRole}",
                    recipientRole
                );
            }
            else
            {
                _logger.LogDebug(
                    "Found {UserCount} active user(s) with role {RecipientRole}",
                    users.Count,
                    recipientRole
                );
            }

            return users;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error retrieving recipient emails for role {RecipientRole}: {ErrorMessage}",
                recipientRole,
                ex.Message
            );
            return new List<string>();
        }
    }
}
