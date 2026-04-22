using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Velex.Data;
using Velex.Models;
using Velex.Helpers;
using System.Linq;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Velex.Pages.Equipment;

[AuthorizeRole(UserRoles.SPV, UserRoles.STAFF, UserRoles.SH, UserRoles.MANAGER)]
public class MappingModel : BaseAuthModel
{
    private readonly AppDbContext _db;
    public MappingModel(AppDbContext db) { _db = db; }

    public List<SelectListItem> DisciplineOptions { get; private set; } = new();
    public List<SelectListItem> EquipmentTypeOptions { get; private set; } = new();
    public List<SelectListItem> UnitAreaOptions { get; private set; } = new();

    public void OnGet()
    {
        var user = CurrentUser;
        var selectedDisciplineId = (user != null && user.Role == UserRoles.STAFF) ? user.DisciplineId : null;
        var disciplines = _db.Disciplines.OrderBy(x => x.Name).ToList();
        DisciplineOptions = disciplines.Select(d => new SelectListItem
        {
            Value = d.Id.ToString(),
            Text = d.Name,
            Selected = selectedDisciplineId.HasValue && d.Id == selectedDisciplineId.Value
        }).ToList();

        var typesQuery = _db.EquipmentTypes.AsQueryable();
        if (selectedDisciplineId.HasValue)
        {
            typesQuery = typesQuery.Where(x => x.DisciplineId == selectedDisciplineId.Value);
        }
        EquipmentTypeOptions = typesQuery
            .OrderBy(x => x.Name)
            .Select(t => new SelectListItem
            {
                Value = t.Id.ToString(),
                Text = t.Name
            })
            .ToList();

        var units = _db.UnitAreas
            .OrderBy(x => x.Code)
            .ToList();
        UnitAreaOptions = units.Select(u => new SelectListItem
        {
            Value = u.Id.ToString(),
            Text = $"{u.Code} - {u.Name}"
        }).ToList();
    }

    public JsonResult OnGetFilterByDiscipline(List<int> disciplineIds)
    {
        var typesQuery = _db.EquipmentTypes.AsQueryable();

        if (disciplineIds != null && disciplineIds.Any())
        {
            typesQuery = typesQuery.Where(x => disciplineIds.Contains((int)x.DisciplineId!));
        }

        var types = typesQuery
            .OrderBy(x => x.Name)
            .Select(x => new { id = x.Id, name = x.Name })
            .ToList();

        return new JsonResult(new { equipmentTypes = types });
    }

    public async Task<JsonResult> OnPostLoadDataAsync([FromBody] DataTableRequest request)
    {
        var query = from em in _db.EquipmentMappings
                    where em.DeletedAt == null
                    join ua in _db.UnitAreas on em.UnitAreaId equals ua.Id
                    join et in _db.EquipmentTypes on em.EquipmentTypeId equals et.Id
                    select new { em, ua, et };

        var user = CurrentUser;

        if (user != null && user.MaintenanceAreaId.HasValue &&
            (user.Role == UserRoles.STAFF || user.Role == UserRoles.SPV || user.Role == UserRoles.SH))
        {
            query = query.Where(x => _db.MAUnitAreas.Any(ma => ma.UnitAreaId == x.ua.Id && ma.MaintenanceAreaId == user.MaintenanceAreaId.Value));
        }

        var discSet = new HashSet<int>();
        var typeSet = new HashSet<int>();
        var unitSet = new HashSet<int>();

        if (!string.IsNullOrWhiteSpace(request.DiscIds))
        {
            foreach (var token in request.DiscIds.Split(',', StringSplitOptions.RemoveEmptyEntries))
                if (int.TryParse(token, out var v)) discSet.Add(v);
        }
        if (!string.IsNullOrWhiteSpace(request.TypeIds))
        {
            foreach (var token in request.TypeIds.Split(',', StringSplitOptions.RemoveEmptyEntries))
                if (int.TryParse(token, out var v)) typeSet.Add(v);
        }
        if (!string.IsNullOrWhiteSpace(request.UnitIds))
        {
            foreach (var token in request.UnitIds.Split(',', StringSplitOptions.RemoveEmptyEntries))
                if (int.TryParse(token, out var v)) unitSet.Add(v);
        }

        if (discSet.Count > 0)
            query = query.Where(x => x.et.DisciplineId != null && discSet.Contains(x.et.DisciplineId.Value));

        if (typeSet.Count > 0)
            query = query.Where(x => typeSet.Contains(x.em.EquipmentTypeId));

        if (unitSet.Count > 0)
            query = query.Where(x => unitSet.Contains(x.ua.Id));

        if (!string.IsNullOrWhiteSpace(request.Progress))
        {
            var progressFilter = request.Progress.ToLowerInvariant();
            if (progressFilter == "new")
                query = query.Where(x => x.em.Progress == 0m && !_db.EquipmentMappingActivities.Any(a => a.EquipmentMappingId == x.em.Id));
            else if (progressFilter == "ny")
                query = query.Where(x =>
                    _db.EquipmentMappingActivities
                        .Where(act => act.EquipmentMappingId == x.em.Id)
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
                );
            else if (progressFilter == "in")
                query = query.Where(x => x.em.Progress >= 1m && x.em.Progress <= 100m && !x.em.IsFinalApprove);
            else if (progressFilter == "done")
                query = query.Where(x => x.em.Progress == 100m && x.em.IsFinalApprove);
        }

        if (!string.IsNullOrEmpty(request.Search?.Value))
        {
            var search = request.Search.Value.Trim();
            var pattern = $"%{search}%";
            query = query.Where(x =>
                EF.Functions.Like(x.ua.Code, pattern) ||
                EF.Functions.Like(x.ua.Name, pattern) ||
                EF.Functions.Like(x.et.Name, pattern) ||
                EF.Functions.Like(x.em.TagNumber, pattern) ||
                EF.Functions.Like(x.em.Description, pattern)
            );
        }

        var totalRecords = await query.CountAsync();

        if (request.Order != null && request.Order.Count > 0)
        {
            var order = request.Order[0];
            var asc = order.Dir == "asc";
            // Column mapping: 0=Image, 1=Tag, 2=UnitCode, 3=UnitName, 4=Type, 5=TotalIssues, 6=Progress
            switch (order.Column)
            {
                case 1: query = asc ? query.OrderBy(x => x.em.TagNumber) : query.OrderByDescending(x => x.em.TagNumber); break;
                case 2: query = asc ? query.OrderBy(x => x.ua.Code) : query.OrderByDescending(x => x.ua.Code); break;
                case 3: query = asc ? query.OrderBy(x => x.ua.Name) : query.OrderByDescending(x => x.ua.Name); break;
                case 4: query = asc ? query.OrderBy(x => x.et.Name) : query.OrderByDescending(x => x.et.Name); break;
                case 5:
                    query = asc
                        ? query.OrderBy(x =>
                            (from issue in _db.EquipmentMappingActivityIssues
                             join act in _db.EquipmentMappingActivities on issue.EquipmentMappingActivityId equals act.Id
                             where act.EquipmentMappingId == x.em.Id
                             select issue.Id).Count()
                        )
                        : query.OrderByDescending(x =>
                            (from issue in _db.EquipmentMappingActivityIssues
                             join act in _db.EquipmentMappingActivities on issue.EquipmentMappingActivityId equals act.Id
                             where act.EquipmentMappingId == x.em.Id
                             select issue.Id).Count()
                        );
                    break;
                case 6: query = asc ? query.OrderBy(x => x.em.Progress) : query.OrderByDescending(x => x.em.Progress); break;
                default: query = query.OrderByDescending(x => x.em.CreatedAt); break;
            }
        }
        else
        {
            query = query.OrderByDescending(x => x.em.CreatedAt);
        }

        var data = await query
            .Skip(request.Start)
            .Take(request.Length)
            .Select(x => new
            {
                x.em.Id,
                x.em.TagNumber,
                UnitCode = x.ua.Code,
                UnitName = x.ua.Name,
                TypeName = x.et.Name,
                TotalIssues = (from issue in _db.EquipmentMappingActivityIssues
                               join act in _db.EquipmentMappingActivities on issue.EquipmentMappingActivityId equals act.Id
                               where act.EquipmentMappingId == x.em.Id
                               select issue.Id).Count(),
                x.em.Progress,
                ManagerApprovedDate = _db.EquipmentMappingActivities
                    .Where(a => a.EquipmentMappingId == x.em.Id)
                    .OrderByDescending(a => a.UpdatedAt)
                    .SelectMany(a => _db.EquipmentMappingActivityApprovals
                        .Where(app => app.EquipmentMappingActivityId == a.Id && app.RoleId == UserRoles.MANAGER && app.Status))
                    .Select(app => (DateTime?)app.UpdatedAt)
                    .FirstOrDefault(),
                Thumbnail = _db.MappingImages
                    .Where(m => m.EquipmentMappingId == x.em.Id && m.IsThumbnail)
                    .Select(m => m.Path)
                    .FirstOrDefault()
            })
            .ToListAsync();

        return new JsonResult(new
        {
            draw = request.Draw,
            recordsTotal = totalRecords,
            recordsFiltered = totalRecords,
            data = data.Select(x => new
            {
                id = x.Id,
                tag = x.TagNumber,
                unitCode = x.UnitCode,
                unit = x.UnitName,
                type = x.TypeName,
                totalIssues = x.TotalIssues,
                progress = x.Progress,
                managerDate = x.ManagerApprovedDate.HasValue ? x.ManagerApprovedDate.Value.ToString("dd/MM/yyyy HH:mm") : "-",
                thumb = x.Thumbnail
            })
        });
    }

    public async Task<JsonResult> OnPostDeleteAsync(int id)
    {
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(new { success = false, message = "Unauthorized. Please re-login." });

        if (user.Role != UserRoles.SPV && user.Role != UserRoles.SH)
            return new JsonResult(new { success = false, message = "Unauthorized." });

        var mapping = await _db.EquipmentMappings.FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null);
        if (mapping == null)
            return new JsonResult(new { success = false, message = "Equipment not found." });

        if (!user.MaintenanceAreaId.HasValue)
            return new JsonResult(new { success = false, message = "Unauthorized." });

        var hasAccess = await _db.MAUnitAreas.AnyAsync(ma => ma.UnitAreaId == mapping.UnitAreaId && ma.MaintenanceAreaId == user.MaintenanceAreaId.Value);
        if (!hasAccess)
            return new JsonResult(new { success = false, message = "Unauthorized." });

        var now = DateTime.UtcNow;
        mapping.DeletedAt = now;
        mapping.UpdatedAt = now;
        mapping.UpdatedBy = user.Id;
        await _db.SaveChangesAsync();

        return new JsonResult(new { success = true });
    }

    public class DataTableRequest
    {
        public int Draw { get; set; }
        public int Start { get; set; }
        public int Length { get; set; }
        public Search? Search { get; set; }
        public List<Order>? Order { get; set; }
        public string? DiscIds { get; set; }
        public string? TypeIds { get; set; }
        public string? UnitIds { get; set; }
        public string? Progress { get; set; }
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
