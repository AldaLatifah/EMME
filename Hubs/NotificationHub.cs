using Microsoft.AspNetCore.SignalR;
using Velex.Data;
using Microsoft.EntityFrameworkCore;
using Velex.Helpers;
using Velex.Models;
using DocumentFormat.OpenXml.Office2010.Excel;

namespace Velex.Hubs;

[AuthorizeRole(UserRoles.SPV, UserRoles.STAFF, UserRoles.SH, UserRoles.MANAGER)]
public class NotificationHub : Hub
{
    private readonly AppDbContext _db;
    public NotificationHub(AppDbContext db)
    {
        _db = db;
    }
    public async Task JoinMyGroup()
    {
        var user = SessionHelper.GetUserSession(Context.GetHttpContext()!);
        if (user == null) return;

        var roleText = UserRoles.ToText(user.Role);
        Console.WriteLine($"JOIN TO GROUP : {roleText}");
        await Groups.AddToGroupAsync(Context.ConnectionId, roleText);
    }

    public async Task<List<Notification>> GetInitialNotifications()
    {
        var httpContext = Context.GetHttpContext();
        var user = SessionHelper.GetUserSession(httpContext!);

        if (user == null)
            return new List<Notification>();

        var query =
            from ntf in _db.EquipmentMappingActivityNotifications
            join act in _db.EquipmentMappingActivities on ntf.EquipmentMappingActivityId equals act.Id
            join map in _db.EquipmentMappings on act.EquipmentMappingId equals map.Id
            join et in _db.EquipmentTypes on map.EquipmentTypeId equals et.Id
            join mau in _db.MAUnitAreas on map.UnitAreaId equals mau.UnitAreaId
            where ntf.RecipientRole == user.Role
            select new
            {
                map.Id,
                map.Progress,
                act.CurrentRoleId,
                ntf.RecipientRole,
                map.IsFinalApprove,
                ntf.EquipmentMappingActivityId,
                ntf.Message,
                ntf.IsRead,
                ntf.CreatedAt,
                NotificationId = ntf.Id,
                et.DisciplineId,
                mau.MaintenanceAreaId
            };

        if (user.Role == UserRoles.STAFF)
        {
            query = query.Where(x =>
                x.DisciplineId == user.DisciplineId &&
                x.MaintenanceAreaId == user.MaintenanceAreaId
            );
        }
        else if (user.Role == UserRoles.SPV)
        {
            query = query.Where(x =>
                x.MaintenanceAreaId == user.MaintenanceAreaId
            );
        }
        else if (user.Role == UserRoles.SH)
        {
            query = query.Where(x =>
                x.MaintenanceAreaId == user.MaintenanceAreaId
            );
        }
        else if (user.Role == UserRoles.MANAGER)
        {
            query = query.Where(x =>
                x.RecipientRole == UserRoles.MANAGER && !x.IsFinalApprove
            );
        }

        return await query
            .OrderBy(x => x.IsRead)
            .ThenByDescending(x => x.CreatedAt)
            .Take(20)
            .Select(x => new Notification
            {
                Id = x.Id,
                MappingId = x.Id,
                NotificationId = x.NotificationId,
                EquipmentActivityId = x.EquipmentMappingActivityId,
                Message = x.Message,
                Status = x.IsRead,
                Date = x.CreatedAt
            })
            .ToListAsync();
    }

    public override async Task OnConnectedAsync()
    {
        var httpContext = Context.GetHttpContext();
        if (httpContext == null)
        {
            await base.OnConnectedAsync();
            return;
        }

        var user = SessionHelper.GetUserSession(httpContext);
        if (user != null)
        {
            var roleText = UserRoles.ToText(user.Role);
            Console.WriteLine($"ON CONNECTED : {roleText}");
            await Groups.AddToGroupAsync(Context.ConnectionId, roleText);
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var httpContext = Context.GetHttpContext();
        if (httpContext != null)
        {
            var user = SessionHelper.GetUserSession(httpContext);
            if (user != null)
            {
                var roleText = UserRoles.ToText(user.Role);
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, roleText);
            }
        }

        await base.OnDisconnectedAsync(exception);
    }

}
