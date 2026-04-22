using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Velex.Data;
using Velex.Models;
using Velex.Helpers;
using System.Linq;

namespace Velex.Pages.Dashboard;
public class IndexModel : BaseAuthModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) { _db = db; }

    public class DailyMapping
    {
        public DateOnly InfoDate { get; set; }
        public int Total { get; set; } = 0;
    }

    public class MappingSummary
    {
        public int All { get; set; } = 0;
        public int Ready { get; set; } = 0;
        public int Check { get; set; } = 0;
        public int OnGoing { get; set; } = 0;
    }

    public class DailyMonitoring
    {
        public DateOnly InfoDate { get; set; }
        public int Total { get; set; } = 0;
    }

    public class MonitoringSummary
    {
        public int Running { get; set; } = 0;
        public int NotRunning { get; set; } = 0;
        public int UnderRepair { get; set; } = 0;
        public int Idle { get; set; } = 0;
    }


    public void OnGet() { }

    public async Task<IActionResult> OnGetReportSummary()
    {
        try
        {
            var user = CurrentUser;

            if (user == null)
            {
                return new JsonResult(new
                {
                    success = false,
                    message = "Session has expired, please re-login again!"
                });
            }


            var query = from em in _db.EquipmentMappings
                        join ua in _db.MAUnitAreas on em.UnitAreaId equals ua.UnitAreaId
                        join ma in _db.MaintenanceAreas on ua.MaintenanceAreaId equals ma.Id
                        join et in _db.EquipmentTypes on em.EquipmentTypeId equals et.Id
                        where em.DeletedAt == null
                        select new
                        {
                            em.Id,
                            em.Status,
                            em.Progress,
                            em.IsFinalApprove,
                            CreatedDate = em.CreatedAt.Date,
                            DisciplineId = et.DisciplineId,
                            MaintenanceAreaId = ma.Id
                        };

            if (user.Role.Equals(UserRoles.STAFF))
                query = query.Where(x => x.DisciplineId == user.DisciplineId && x.MaintenanceAreaId == user.MaintenanceAreaId);
            else if(user.Role.Equals(UserRoles.SPV) || user.Role.Equals(UserRoles.SH))
                query = query.Where(x => x.MaintenanceAreaId == user.MaintenanceAreaId);

            var monitoring = new MonitoringSummary
            {
                Running = await query.CountAsync(x => x.Progress == 100m && x.IsFinalApprove && x.Status == 2),
                NotRunning = await query.CountAsync(x => x.Progress == 100m && x.IsFinalApprove && x.Status == 0),
                Idle = await query.CountAsync(x => x.Status == 1 && x.Progress == 100m && x.IsFinalApprove),
                UnderRepair = await (
                    from em in query
                    join mi in _db.MonitoringRepairActivities
                        on em.Id equals mi.EquipmentMappingId
                    where em.Progress == 100m && em.IsFinalApprove && mi.EndDate == null
                    select em.Id
                )
                .Distinct()
                .CountAsync()
            };

            var today = DateTime.Today;
            var startDate = today.AddDays(-6);

            var dailyMonitoring = await (
                from em in query
                join ma in _db.MonitoringActivities
                on em.Id equals ma.EquipmentMappingId
                where ma.CreatedAt >= startDate && ma.CreatedAt < today.AddDays(1)
                group new { em, ma } by ma.CreatedAt.Date into g
                select new DailyMonitoring
                {
                    InfoDate = DateOnly.FromDateTime(g.Key),
                    Total = g.Select(x => x.em.Id).Distinct().Count()
                }
            )
            .OrderBy(x => x.InfoDate)
            .ToListAsync();

            var mapping = new MappingSummary
            {
                All = await query.CountAsync(),
                Ready = await query.CountAsync(em =>
                    em.Progress == 100m && em.IsFinalApprove
                ),
                OnGoing = await query.CountAsync(em => 
                    em.Progress >= 1m && em.Progress <= 100m && !em.IsFinalApprove
                ),
                Check = await query.CountAsync(em =>
                    _db.EquipmentMappingActivities
                        .Where(act => act.EquipmentMappingId == em.Id)
                        .OrderByDescending(act => act.CreatedAt)
                        .Select(act =>
                            act.StatusActivity == ActivityStatus.Approved &&
                            act.StatusNyCheck == 1 &&
                            act.Progress == 0m &&
                            _db.EquipmentMappingActivityApprovals.Any(app =>
                                app.EquipmentMappingActivityId == act.Id &&
                                app.RoleId == UserRoles.SH &&
                                app.Status == true
                            )
                        )
                        .FirstOrDefault()
                )    
            };

            var dailyMapping = await (
                from em in query
                join act in _db.EquipmentMappingActivities on em.Id equals act.EquipmentMappingId
                join ap in _db.EquipmentMappingActivityApprovals on act.Id equals ap.EquipmentMappingActivityId
                where
                    em.Progress == 100m &&
                    em.IsFinalApprove &&
                    ap.RoleId == UserRoles.MANAGER &&
                    ap.Status == true
                group em by DateOnly.FromDateTime(ap.UpdatedAt) into g
                select new DailyMapping
                {
                    InfoDate = g.Key,
                    Total = g.Select(x => x.Id).Distinct().Count()
                }
            )
            .OrderBy(x => x.InfoDate)
            .ToListAsync();

            return new JsonResult(new
            {
                success = true,
                mapping = new {
                    summary = mapping,
                    daily = dailyMapping
                },
                monitoring = new
                {
                    summary = monitoring,
                    daily = dailyMonitoring
                }

            });
        }
        catch (Exception ex)
        {
            return new JsonResult(new
            {
                success = false,
                message = $"Error: {ex.Message}"
            });
        }
    }
}
