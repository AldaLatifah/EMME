using Velex.Models;

namespace Velex.Services.Interfaces;

public interface IEmailService
{
    Task<bool> SendNotificationEmailAsync(EquipmentMappingActivityNotification notification);
}
