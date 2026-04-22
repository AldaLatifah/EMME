using DocumentFormat.OpenXml.Office.CustomUI;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Velex.Data;
using Velex.Helpers;
using Velex.Models;
using Velex.Services.Interfaces;

namespace Velex.Pages.ActionRequired;

public class EquipmentMappingActivityViewModel
{
    public int Id { get; set; }
    public int ActivityId { get; set; }
    public int ApprovalId { get; set; }
    public string Equipment { get; set; } = string.Empty;
    public string Activity { get; set; } = string.Empty;
    public string Discipline { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string Status { get; set; } = string.Empty;
    public int CreatedBy { get; set; }
}

public class BaseQuery
{
    public int? ApprovalId { get; set; }
    public int ActivityId { get; set; }
    public int MappingId { get; set; }
    public string Equipment { get; set; } = string.Empty;
    public string Activity { get; set; } = string.Empty;
    public decimal Progress { get; set; }
    public decimal ProgressActivity { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? RejectedAt { get; set; }
    public ActivityStatus StatusActivity { get; set; }
    public int CreatedBy { get; set; }
    public int DisciplineId { get; set; }
    public string Discipline { get; set; } = string.Empty;
    public int CurrentRoleId { get; set; }
    public bool IsFinalApprove { get; set; }
    public int UnitAreaId { get; set; }
}
public static class IQueryableExtensions
{
    public static IQueryable<T> OrderByDynamic<T>(this IQueryable<T> query, string propertyName)
    {
        return query.OrderBy(e => EF.Property<object>(e!, propertyName));
    }

    public static IQueryable<T> OrderByDescendingDynamic<T>(this IQueryable<T> query, string propertyName)
    {
        return query.OrderByDescending(e => EF.Property<object>(e!, propertyName));
    }
}

public class DataTablesSearch
{
    public string Value { get; set; } = string.Empty;
    public bool Regex { get; set; } = false;
}
public class DataTablesRequest
{
    public int Draw { get; set; }
    public int Start { get; set; }
    public int Length { get; set; }
    public List<DataTablesOrder> Order { get; set; } = new();
    public List<DataTablesColumn> Columns { get; set; } = new();
    public DataTablesSearch Search { get; set; } = new();
}

public class DataTablesOrder { public int Column { get; set; } public string Dir { get; set; } = "asc"; }
public class DataTablesColumn { public string Data { get; set; } = string.Empty; public string Name { get; set; } = string.Empty; public bool Searchable { get; set; } = true; public bool Orderable { get; set; } = true; }


[AuthorizeRole(UserRoles.SPV, UserRoles.STAFF, UserRoles.SH, UserRoles.MANAGER)]
public class IndexModel : BaseAuthModel
{
    private readonly AppDbContext _db;
    private readonly INotificationService _notificationService;
    public IndexModel(AppDbContext db, INotificationService notificationService)
    {
        _db = db;
        _notificationService = notificationService;
    }

    public void OnGet() { }

    public async Task<IActionResult> OnPostLoadData([FromBody] DataTablesRequest request)
    {
        if (request == null)
        {
            return new JsonResult(new
            {
                draw = 0,
                recordsTotal = 0,
                recordsFiltered = 0,
                data = new List<object>()
            });
        }

        var user = CurrentUser;
        if (user == null) return Unauthorized();

        IQueryable<BaseQuery> baseQuery;

        if (user.Role == UserRoles.STAFF)
        {
            baseQuery =
                from b in _db.EquipmentMappingActivities
                join a in _db.EquipmentMappings on b.EquipmentMappingId equals a.Id
                join d in _db.UnitAreas on a.UnitAreaId equals d.Id
                join f in _db.EquipmentTypes on a.EquipmentTypeId equals f.Id
                join g in _db.Disciplines on f.DisciplineId equals g.Id
                where b.StatusActivity == ActivityStatus.Reject
                    && f.DisciplineId == user.DisciplineId
                    && a.DeletedAt == null
                select new BaseQuery
                {
                    ApprovalId = null,
                    ActivityId = b.Id,
                    MappingId = a.Id,
                    Equipment = a.TagNumber,
                    Activity = b.Name,
                    CreatedAt = b.CreatedAt,
                    RejectedAt = null,
                    StatusActivity = b.StatusActivity,
                    CreatedBy = b.CreatedBy,
                    DisciplineId = (int)f.DisciplineId!,
                    Discipline = g.Name,
                    CurrentRoleId = b.CurrentRoleId,
                    IsFinalApprove = a.IsFinalApprove,
                    UnitAreaId = d.Id
                };
        }
        else
        {
            baseQuery =
                from c in _db.EquipmentMappingActivityApprovals
                join b in _db.EquipmentMappingActivities on c.EquipmentMappingActivityId equals b.Id
                join a in _db.EquipmentMappings on b.EquipmentMappingId equals a.Id
                join d in _db.UnitAreas on a.UnitAreaId equals d.Id
                join f in _db.EquipmentTypes on a.EquipmentTypeId equals f.Id
                join g in _db.Disciplines on f.DisciplineId equals g.Id
                where c.RoleId == user.Role && !c.Status && a.DeletedAt == null
                select new BaseQuery
                {
                    ApprovalId = c.Id,
                    ActivityId = b.Id,
                    MappingId = a.Id,
                    Equipment = a.TagNumber,
                    Activity = b.Name,
                    CreatedAt = b.CreatedAt,
                    RejectedAt = c.UpdatedAt,
                    StatusActivity = b.StatusActivity,
                    Progress = a.Progress,
                    ProgressActivity = b.Progress,
                    CreatedBy = b.CreatedBy,
                    DisciplineId = (int)f.DisciplineId!,
                    Discipline = g.Name,
                    CurrentRoleId = b.CurrentRoleId,
                    IsFinalApprove = a.IsFinalApprove,
                    UnitAreaId = d.Id
                };

            if (user.Role == UserRoles.SPV || user.Role == UserRoles.SH)
            {
                baseQuery =
                    from x in baseQuery
                    join ma in _db.MAUnitAreas
                        on x.UnitAreaId equals ma.UnitAreaId
                    where ma.MaintenanceAreaId == user.MaintenanceAreaId
                    select x;
            }

            if (user.Role == UserRoles.MANAGER)
            {
                baseQuery = baseQuery.Where(x =>
                    !x.IsFinalApprove
                    && x.Progress == 100m
                    && x.ProgressActivity == 100m
                    && x.CurrentRoleId == UserRoles.MANAGER
                );
            }

            if (user.Role == UserRoles.SPV)
            {
                baseQuery = baseQuery.Where(x => x.StatusActivity == ActivityStatus.WaitingForApproval
                                        && x.CurrentRoleId == UserRoles.SPV);
            }
            else if (user.Role == UserRoles.SH)
            {
                baseQuery = baseQuery.Where(x => x.CurrentRoleId == UserRoles.SH);
            }
        }

        var recordsTotal = await baseQuery.CountAsync();
        var searchValue = request.Search?.Value?.Trim().ToLower();
        if (!string.IsNullOrEmpty(searchValue))
        {
            baseQuery = baseQuery.Where(x =>
                x.Activity.ToLower().Contains(searchValue) ||
                x.Equipment.ToLower().Contains(searchValue) ||
                x.Discipline.ToLower().Contains(searchValue)
            );
        }

        var recordsFiltered = await baseQuery.CountAsync();

        var groupedQuery = baseQuery
            .GroupBy(x => new { x.MappingId, x.ActivityId, x.ApprovalId, x.Equipment, x.Activity, x.Discipline, x.StatusActivity, x.CreatedBy })
            .Select(g => new
            {
                g.Key.MappingId,
                g.Key.ActivityId,
                g.Key.ApprovalId,
                g.Key.Equipment,
                g.Key.Activity,
                g.Key.Discipline,
                Date = user.Role == UserRoles.STAFF ? g.Max(x => x.CreatedAt) : g.Max(x => x.RejectedAt ?? x.CreatedAt),
                Status = g.Key.StatusActivity,
                CreatedBy = g.Key.CreatedBy
            });

        if (request.Order != null && request.Order.Any())
        {
            var order = request.Order.First();
            var colIndex = order.Column;
            var dir = order.Dir?.ToLower() ?? "asc";

            var colData = request.Columns.ElementAtOrDefault(colIndex)?.Data?.ToLower();
            var columnMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "equipment", "Equipment" },
                { "activity", "Activity" },
                { "discipline", "Discipline" },
                { "date", "Date" },
                { "status", "Status" }
            };

            if (!string.IsNullOrEmpty(colData) && columnMap.ContainsKey(colData))
            {
                var prop = columnMap[colData];
                groupedQuery = (dir == "asc") ? prop switch
                {
                    "Equipment" => groupedQuery.OrderBy(x => x.Equipment),
                    "Activity" => groupedQuery.OrderBy(x => x.Activity),
                    "Discipline" => groupedQuery.OrderBy(x => x.Discipline),
                    "Date" => groupedQuery.OrderBy(x => x.Date),
                    "Status" => groupedQuery.OrderBy(x => x.Status),
                    _ => groupedQuery.OrderByDescending(x => x.Date)
                }
                : prop switch
                {
                    "Equipment" => groupedQuery.OrderByDescending(x => x.Equipment),
                    "Activity" => groupedQuery.OrderByDescending(x => x.Activity),
                    "Discipline" => groupedQuery.OrderBy(x => x.Discipline),
                    "Date" => groupedQuery.OrderByDescending(x => x.Date),
                    "Status" => groupedQuery.OrderByDescending(x => x.Status),
                    _ => groupedQuery.OrderByDescending(x => x.Date)
                };
            }
            else
            {
                groupedQuery = groupedQuery.OrderByDescending(x => x.Date);
            }
        }
        else
        {
            groupedQuery = groupedQuery.OrderByDescending(x => x.Date);
        }

        var pageData = await groupedQuery
            .Skip(request.Start)
            .Take(request.Length)
            .ToListAsync();

        var result = pageData.Select(x => new EquipmentMappingActivityViewModel
        {
            Id = x.MappingId,
            ApprovalId = x.ApprovalId ?? 0,
            ActivityId = x.ActivityId,
            Equipment = x.Equipment,
            Activity = x.Activity,
            Discipline = x.Discipline,
            Date = x.Date,
            Status = x.Status.ToString(),
            CreatedBy = x.CreatedBy
        }).ToList();

        return new JsonResult(new
        {
            draw = request.Draw,
            recordsTotal = recordsTotal,
            recordsFiltered = recordsFiltered,
            data = result,
            IsStaff = user.Role == UserRoles.STAFF
        });
    }

    public async Task<IActionResult> OnGetActionCount()
    {
        var user = CurrentUser;
        if (user == null) return new JsonResult(0);

        IQueryable<BaseQuery> query;

        if (user.Role == UserRoles.STAFF)
        {
            query =
                from b in _db.EquipmentMappingActivities
                join a in _db.EquipmentMappings on b.EquipmentMappingId equals a.Id
                join d in _db.UnitAreas on a.UnitAreaId equals d.Id
                join f in _db.EquipmentTypes on a.EquipmentTypeId equals f.Id
                where b.StatusActivity == ActivityStatus.Reject
                    && f.DisciplineId == user.DisciplineId
                    && a.DeletedAt == null
                select new BaseQuery
                {
                    ApprovalId = null,
                    ActivityId = b.Id,
                    MappingId = a.Id,
                    Equipment = a.TagNumber,
                    Activity = b.Name,
                    CreatedAt = b.CreatedAt,
                    RejectedAt = null,
                    StatusActivity = b.StatusActivity,
                    CreatedBy = b.CreatedBy,
                    DisciplineId = (int)f.DisciplineId!,
                    CurrentRoleId = b.CurrentRoleId,
                    IsFinalApprove = a.IsFinalApprove,
                    UnitAreaId = d.Id
                };
        }
        else
        {
            query =
                from c in _db.EquipmentMappingActivityApprovals
                join b in _db.EquipmentMappingActivities on c.EquipmentMappingActivityId equals b.Id
                join a in _db.EquipmentMappings on b.EquipmentMappingId equals a.Id
                join d in _db.UnitAreas on a.UnitAreaId equals d.Id
                join f in _db.EquipmentTypes on a.EquipmentTypeId equals f.Id
                where a.DeletedAt == null
                select new BaseQuery
                {
                    ApprovalId = c.Id,
                    ActivityId = b.Id,
                    MappingId = a.Id,
                    Equipment = a.TagNumber,
                    Activity = b.Name,
                    Progress = a.Progress,
                    ProgressActivity = b.Progress,
                    CreatedAt = b.CreatedAt,
                    RejectedAt = c.UpdatedAt,
                    StatusActivity = b.StatusActivity,
                    CreatedBy = b.CreatedBy,
                    DisciplineId = (int)f.DisciplineId!,
                    CurrentRoleId = b.CurrentRoleId,
                    IsFinalApprove = a.IsFinalApprove,
                    UnitAreaId = d.Id
                };

            if (user.Role == UserRoles.SPV || user.Role == UserRoles.SH)
            {
                query =
                    from x in query
                    join ma in _db.MAUnitAreas
                        on x.UnitAreaId equals ma.UnitAreaId
                    where ma.MaintenanceAreaId == user.MaintenanceAreaId
                    select x;
            }

            if (user.Role == UserRoles.MANAGER)
            {
                query = query.Where(x =>
                    !x.IsFinalApprove
                    && x.Progress == 100m
                    && x.ProgressActivity == 100m
                    && x.CurrentRoleId == UserRoles.MANAGER
                );
            }

            if (user.Role == UserRoles.SPV)
            {
                query = query.Where(x =>
                    x.StatusActivity == ActivityStatus.WaitingForApproval
                    && x.CurrentRoleId == UserRoles.SPV
                );
            }
            else if (user.Role == UserRoles.SH)
            {
                query = query.Where(x => x.CurrentRoleId == UserRoles.SH);
            }
        }

        var count = await query
            .GroupBy(x => new { x.ActivityId, x.Equipment, x.Activity, x.StatusActivity, x.CreatedBy })
            .CountAsync();

        return new JsonResult(count);
    }

    public async Task<IActionResult> OnPostGlobalApproved([FromBody] List<int> ids)
    {
        if (ids == null || !ids.Any())
            return BadRequest(new { success = false, message = "No activities selected." });

        var user = CurrentUser;
        if (user == null)
            return Unauthorized();

        var now = DateTime.UtcNow;

        await using var tx = await _db.Database.BeginTransactionAsync();

        try
        {
            var approvals = await (
                from appr in _db.EquipmentMappingActivityApprovals
                join act in _db.EquipmentMappingActivities
                    on appr.EquipmentMappingActivityId equals act.Id
                join map in _db.EquipmentMappings
                    on act.EquipmentMappingId equals map.Id
                join ua in _db.UnitAreas
                    on map.UnitAreaId equals ua.Id
                where ids.Contains(appr.Id)
                    && appr.RoleId == user.Role
                    && map.DeletedAt == null
                    && (
                            user.Role == UserRoles.MANAGER ||
                            _db.MAUnitAreas.Any(ma =>
                                ma.UnitAreaId == ua.Id &&
                                ma.MaintenanceAreaId == user.MaintenanceAreaId
                            )
                        )
                select new { appr, act, map }
            ).ToListAsync();

            if (!approvals.Any())
                return NotFound(new { success = false });

            var activities = approvals.Select(x => new { x.act.Id, x.act.Name }).Distinct().ToList();
            var activityIds = activities.Select(x => x.Id).ToList();
            var mappingIds = approvals.Select(x => x.map.Id).Distinct().ToList();

            var logs = new List<EquipmentMappingLog>();
            var notifications = new List<EquipmentMappingActivityNotification>();

            await _db.EquipmentMappingActivityApprovals
                .Where(a => ids.Contains(a.Id))
                .ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.Status, true)
                    .SetProperty(a => a.UpdatedAt, now)
                    .SetProperty(a => a.UpdatedBy, user.Id)
                );

            logs.AddRange(approvals.Select(x => new EquipmentMappingLog
            {
                EquipmentMappingActivityId = x.act.Id,
                Note = $"{UserRoles.ToText(user.Role)} <b>\"{user.Name}\"</b> has approved this activity.",
                CreatedAt = now,
                UpdatedAt = now,
                CreatedBy = user.Id,
                UpdatedBy = user.Id
            }));

            if (user.Role == UserRoles.SPV)
            {
                notifications.AddRange(
                    activities.Select(a => new EquipmentMappingActivityNotification
                    {
                        EquipmentMappingActivityId = a.Id,
                        RecipientRole = UserRoles.SH,
                        Message = $"Activity \"{a.Name}\" need your approval.",
                        CreatedAt = now,
                        CreatedBy = user.Id,
                        UpdatedAt = now,
                        UpdatedBy = user.Id,
                        IsRead = false
                    })
                );

            }

            if (user.Role == UserRoles.SH)
            {
                var activityProgress = await (
                    from inst in _db.EquipmentMappingInstallations
                    join act in _db.EquipmentMappingActivities
                        on inst.EquipmentMappingActivityId equals act.Id
                    join apr in _db.EquipmentMappingActivityApprovals
                        on act.Id equals apr.EquipmentMappingActivityId
                    where mappingIds.Contains(act.EquipmentMappingId) 
                    && apr.Status && act.CurrentRoleId == UserRoles.SH
                    group inst by new
                    {
                        act.Id,
                        act.EquipmentMappingId
                    } into g
                    select new
                    {
                        ActivityId = g.Key.Id,
                        MappingId = g.Key.EquipmentMappingId,
                        Progress = g.Any()
                            ? Math.Round(g.Count(x => x.Status) * 100m / g.Count(), 2)
                            : 0m
                    }
                ).ToListAsync();

                foreach (var p in activityProgress)
                {
                    await _db.EquipmentMappingActivities
                        .Where(a => a.Id == p.ActivityId)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(a => a.Progress, p.Progress)
                            .SetProperty(a => a.UpdatedAt, now)
                            .SetProperty(a => a.UpdatedBy, user.Id)
                    );
                }

                var mappingProgress = activityProgress
                .GroupBy(x => x.MappingId)
                .Select(g => g.MaxBy(x => x.ActivityId))
                .Select(x => new
                {
                    MappingId = x!.MappingId,
                    Progress = x.Progress
                })
                .ToList();

                foreach (var m in mappingProgress)
                {
                    await _db.EquipmentMappings
                        .Where(x => x.Id == m.MappingId)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(x => x.Progress, m.Progress)
                            .SetProperty(x => x.UpdatedAt, now)
                            .SetProperty(x => x.UpdatedBy, user.Id)
                        );
                }

                var readyForManager = (
                    from mp in activityProgress
                    join m in _db.EquipmentMappings
                        on mp.MappingId equals m.Id
                    where mp.Progress == 100m
                    select new
                    {
                        mp.MappingId,
                        mp.ActivityId,
                        m.TagNumber
                    }
                ).ToList();

                if(readyForManager.Count() > 0)
                {
                    foreach (var m in readyForManager)
                    {
                        notifications.AddRange(
                            readyForManager.Select(x => new EquipmentMappingActivityNotification
                            {
                                EquipmentMappingActivityId = m.ActivityId,
                                RecipientRole = UserRoles.MANAGER,
                                Message = $"Equipment {m.TagNumber} need your confirmation.",
                                CreatedAt = now,
                                CreatedBy = user.Id,
                                UpdatedAt = now,
                                UpdatedBy = user.Id,
                                IsRead = false
                            })
                        );
                    }
                }
            }

            if (user.Role == UserRoles.MANAGER)
            {
                await _db.EquipmentMappings
                    .Where(m => mappingIds.Contains(m.Id))
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(m => m.IsFinalApprove, true)
                        .SetProperty(m => m.Progress, 100m)
                        .SetProperty(m => m.UpdatedAt, now)
                        .SetProperty(m => m.UpdatedBy, user.Id)
                    );

                await _db.EquipmentMappingActivities
                    .Where(a => activityIds.Contains(a.Id))
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(a => a.StatusReady, 1)
                    );

                notifications.AddRange(
                    from a in approvals
                    from role in new[] { UserRoles.SH, UserRoles.SPV, UserRoles.STAFF }
                    select new EquipmentMappingActivityNotification
                    {
                        EquipmentMappingActivityId = a.act.Id,
                        RecipientRole = role,
                        Message = $"Finalization equipment {a.map.TagNumber} done by Manager {user.Name}.",
                        CreatedAt = now,
                        CreatedBy = user.Id,
                        UpdatedAt = now,
                        UpdatedBy = user.Id,
                        IsRead = false
                    });
            }

            await _db.EquipmentMappingActivities
                .Where(a => activityIds.Contains(a.Id))
                .ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.StatusActivity,
                        user.Role == UserRoles.SH ? ActivityStatus.Approved :
                        user.Role == UserRoles.MANAGER ? ActivityStatus.ApproveByManager : ActivityStatus.WaitingForApproval)
                    .SetProperty(a => a.CurrentRoleId,
                        user.Role == UserRoles.SPV ? UserRoles.SH :
                        user.Role == UserRoles.SH ? UserRoles.MANAGER : 6)
                    .SetProperty(a => a.UpdatedAt, now)
                    .SetProperty(a => a.UpdatedBy, user.Id)
                );

            _db.EquipmentMappingLogs.AddRange(logs);
            _db.EquipmentMappingActivityNotifications.AddRange(notifications);

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            await _notificationService.SendEquipmentMappingNotificationAsync();

            return new JsonResult(new
            {
                success = true,
                message = $"{approvals.Count} activities approved successfully."
            });
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return StatusCode(500, new
            {
                success = false,
                message = "Failed to approve activities.",
                error = ex.Message
            });
        }
    }

}
