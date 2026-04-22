using Microsoft.AspNetCore.SignalR;
using Velex.Hubs;

using Velex.Services.Interfaces;

namespace Velex.Services;
public class NotificationService : INotificationService
{
    private readonly IHubContext<NotificationHub> _hub;

    public NotificationService(IHubContext<NotificationHub> hub)
    {
        _hub = hub;
    }

    public async Task SendEquipmentMappingNotificationAsync()
    {
        await _hub.Clients.All.SendAsync("ReceiveNotification");
    }
}
