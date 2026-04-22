using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Velex.Data;
using Velex.Helpers;
using Velex.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Velex.Pages.Notifications
{
    [AuthorizeRole(UserRoles.SPV, UserRoles.STAFF, UserRoles.SH, UserRoles.MANAGER)]
    public class IndexModel : BaseAuthModel
    {
        private readonly AppDbContext _db;

        public IndexModel(AppDbContext db)
        {
            _db = db;
        }

        public void OnGet()
        {
        }

        public async Task<JsonResult> OnPostLoadDataAsync([FromBody] DataTableRequest request)
        {
            var user = SessionHelper.GetUserSession(HttpContext);
            if (user == null) return new JsonResult(new { draw = request.Draw, recordsTotal = 0, recordsFiltered = 0, data = new object[] { } });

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
            else if (user.Role == UserRoles.SPV || user.Role == UserRoles.SH)
            {
                query = query.Where(x =>
                    x.MaintenanceAreaId == user.MaintenanceAreaId
                );
            }
            else if (user.Role == UserRoles.MANAGER)
            {
                query = query.Where(x =>
                    x.CurrentRoleId == UserRoles.MANAGER
                    && x.Progress == 100
                    && !x.IsFinalApprove
                );
            }

            if (!string.IsNullOrEmpty(request.Search?.Value))
            {
                var search = request.Search.Value.Trim();
                var pattern = $"%{search}%";
                query = query.Where(x =>
                    EF.Functions.Like(x.Message, pattern)
                );
            }

            var totalRecords = await query.CountAsync();

            if (request.Order != null && request.Order.Count > 0)
            {
                var order = request.Order[0];
                var asc = order.Dir == "asc";
                // Column mapping: 0=Message, 1=Date, 2=Status
                switch (order.Column)
                {
                    case 0: query = asc ? query.OrderBy(x => x.Message) : query.OrderByDescending(x => x.Message); break;
                    case 1: query = asc ? query.OrderBy(x => x.CreatedAt) : query.OrderByDescending(x => x.CreatedAt); break;
                    case 2: query = asc ? query.OrderBy(x => x.IsRead) : query.OrderByDescending(x => x.IsRead); break;
                    default: query = query.OrderByDescending(x => x.CreatedAt); break;
                }
            }
            else
            {
                query = query.OrderByDescending(x => x.CreatedAt);
            }

            var data = await query
                .Skip(request.Start)
                .Take(request.Length)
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

            return new JsonResult(new
            {
                draw = request.Draw,
                recordsTotal = totalRecords,
                recordsFiltered = totalRecords,
                data = data.Select(x => new
                {
                    id = x.NotificationId,
                    mappingId = x.MappingId,
                    message = x.Message,
                    date = x.Date.ToString("yyyy-MM-dd HH:mm"),
                    status = x.Status,
                    isRead = x.Status
                })
            });
        }

        public class DataTableRequest
        {
            public int Draw { get; set; }
            public int Start { get; set; }
            public int Length { get; set; }
            public Search? Search { get; set; }
            public List<Order>? Order { get; set; }
        }

        public class Search
        {
            public string? Value { get; set; }
        }

        public class Order
        {
            public int Column { get; set; }
            public string? Dir { get; set; }
        }
    }
}
