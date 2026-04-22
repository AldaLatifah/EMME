using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Velex.Data;
using Velex.Models;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using Velex.Helpers;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Velex.Pages.Equipment;

[AuthorizeRole(UserRoles.SPV, UserRoles.STAFF, UserRoles.SH, UserRoles.MANAGER)]
public class MonitoringModel : BaseAuthModel
{
    private readonly AppDbContext _db;

    public MonitoringModel(AppDbContext db)
    {
        _db = db;
    }

    public List<SelectListItem> DisciplineOptions { get; private set; } = new();
    public List<SelectListItem> EquipmentTypeOptions { get; private set; } = new();
    public List<SelectListItem> UnitAreaOptions { get; private set; } = new();

    [BindProperty(SupportsGet = true)]
    public int? DisciplineId { get; set; }
    public IActionResult OnGet()
    {
        var user = CurrentUser;

        if (user != null && user.Role == UserRoles.STAFF)
        {
            DisciplineId = user.DisciplineId;
        }

        var disciplines = _db.Disciplines
            .OrderBy(x => x.Name)
            .ToList();

        DisciplineOptions = disciplines.Select(d => new SelectListItem
        {
            Value = d.Id.ToString(),
            Text = d.Name,
            Selected = DisciplineId.HasValue && d.Id == DisciplineId.Value
        }).ToList();

        var typesQuery = _db.EquipmentTypes.AsQueryable();

        if (DisciplineId.HasValue)
        {
            typesQuery = typesQuery
                .Where(x => x.DisciplineId == DisciplineId.Value);
        }

        EquipmentTypeOptions = typesQuery
            .OrderBy(x => x.Name)
            .Select(t => new SelectListItem
            {
                Value = t.Id.ToString(),
                Text = t.Name
            }).ToList();


        UnitAreaOptions = _db.UnitAreas
            .OrderBy(x => x.Name)
            .Select(u => new SelectListItem
            {
                Value = u.Id.ToString(),
                Text = u.Name
            }).ToList();

        return Page();
    }

    public JsonResult OnGetFilterByDiscipline(List<int> disciplineIds)
    {
        var typesQuery = _db.EquipmentTypes.AsQueryable();

        if (disciplineIds != null && disciplineIds.Any())
        {
            typesQuery = typesQuery
                .Where(x => disciplineIds.Contains((int)x.DisciplineId!));
        }

        var types = typesQuery
            .OrderBy(x => x.Name)
            .Select(x => new { id = x.Id, name = x.Name })
            .ToList();

        return new JsonResult(new
        {
            equipmentTypes = types
        });
    }
    public async Task<JsonResult> OnPostLoadDataAsync([FromBody] DataTableRequest request)
    {
        var user = CurrentUser;

        var query =
            from e in _db.EquipmentMappings
            join u in _db.UnitAreas on e.UnitAreaId equals u.Id
            join mau in _db.MAUnitAreas on u.Id equals mau.UnitAreaId
            join ma in _db.MaintenanceAreas on mau.MaintenanceAreaId equals ma.Id
            join t in _db.EquipmentTypes on e.EquipmentTypeId equals t.Id
            where e.Progress == 100m && e.IsFinalApprove && e.DeletedAt == null
            select new
            {
                e.Id,
                e.TagNumber,
                e.UpdatedAt,
                e.Status,
                e.Progress,

                UnitAreaId = u.Id,
                UnitArea = u.Code,

                TypeId = e.EquipmentTypeId,
                Type = t.Name,

                DisciplineId = t.DisciplineId,
                MaintenanceAreaId = ma.Id,
                e.IsFinalApprove,

                TotalIssue = _db.MonitoringIssues
                    .Count(mi => mi.EquipmentMappingId == e.Id && mi.Status),
                TotalRepair = _db.MonitoringRepairActivities
                    .Count(ac => ac.EquipmentMappingId == e.Id && ac.EndDate == null),
                ProgressRepair = Math.Round(_db.MonitoringRepairActivities
                    .Where(ac => ac.EquipmentMappingId == e.Id && ac.Progress >= 0m && ac.Progress < 100m)
                    .Select(ac => (decimal?)ac.Progress)
                    .Average() ?? 0,
                    1
                )
            };


        if (user != null &&
            user.MaintenanceAreaId.HasValue &&
            (user.Role == UserRoles.STAFF ||
            user.Role == UserRoles.SPV ||
            user.Role == UserRoles.SH))
        {
            query = query.Where(x =>
                x.MaintenanceAreaId == user.MaintenanceAreaId.Value);
        }

        var discSet = new HashSet<int>();
        var typeSet = new HashSet<int>();
        var unitSet = new HashSet<int>();

        if (!string.IsNullOrWhiteSpace(request.DiscIds))
        {
            foreach (var s in request.DiscIds.Split(',', StringSplitOptions.RemoveEmptyEntries))
                if (int.TryParse(s, out var v)) discSet.Add(v);
        }

        if (!string.IsNullOrWhiteSpace(request.TypeIds))
        {
            foreach (var s in request.TypeIds.Split(',', StringSplitOptions.RemoveEmptyEntries))
                if (int.TryParse(s, out var v)) typeSet.Add(v);
        }

        if (!string.IsNullOrWhiteSpace(request.UnitIds))
        {
            foreach (var s in request.UnitIds.Split(',', StringSplitOptions.RemoveEmptyEntries))
                if (int.TryParse(s, out var v)) unitSet.Add(v);
        }

        if (discSet.Count > 0)
        {
            query = query.Where(x =>
                x.DisciplineId.HasValue &&
                discSet.Contains(x.DisciplineId.Value));
        }
        else if (user != null &&
                user.Role == UserRoles.STAFF &&
                user.DisciplineId.HasValue)
        {
            query = query.Where(x =>
                x.DisciplineId.HasValue &&
                x.DisciplineId.Value == user.DisciplineId.Value);
        }


        if (typeSet.Count > 0)
            query = query.Where(x => typeSet.Contains(x.TypeId));

        if (unitSet.Count > 0)
            query = query.Where(x => unitSet.Contains(x.UnitAreaId));

        // Filter by status from query parameter
        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var statusLower = request.Status.ToLower();
            switch (statusLower)
            {
                case "repair":
                    query = query.Where(x => x.TotalRepair > 0);
                    break;
                case "running":
                    query = query.Where(x => x.Status == 2);
                    break;
                case "idle":
                    query = query.Where(x => x.Status == 1);
                    break;
                case "notrunning":
                    query = query.Where(x => x.Status == 0);
                    break;
            }
        }

        if (!string.IsNullOrEmpty(request.Search?.Value))
        {
            var search = request.Search.Value.Trim();
            var pattern = $"%{search}%";

            query = query.Where(x =>
                EF.Functions.Like(x.TagNumber, pattern) ||
                EF.Functions.Like(x.UnitArea, pattern) ||
                EF.Functions.Like(x.Type, pattern)
            );
        }

        var totalRecords = await query.CountAsync();

        if (request.Order != null && request.Order.Count > 0)
        {
            var order = request.Order[0];
            var asc = order.Dir == "asc";

            query = order.Column switch
            {
                0 => asc ? query.OrderBy(x => x.TagNumber) : query.OrderByDescending(x => x.TagNumber),
                1 => asc ? query.OrderBy(x => x.UnitArea) : query.OrderByDescending(x => x.UnitArea),
                2 => asc ? query.OrderBy(x => x.Type) : query.OrderByDescending(x => x.Type),
                3 => asc ? query.OrderBy(x => x.Status) : query.OrderByDescending(x => x.Status),
                4 => asc ? query.OrderBy(x => x.TotalIssue) : query.OrderByDescending(x => x.TotalIssue),
                5 => asc ? query.OrderBy(x => x.TotalRepair) : query.OrderByDescending(x => x.TotalRepair),
                6 => asc ? query.OrderBy(x => x.ProgressRepair) : query.OrderByDescending(x => x.ProgressRepair),
                _ => query.OrderByDescending(x => x.UpdatedAt)
            };
        }
        else
        {
            query = query.OrderByDescending(x => x.UpdatedAt);
        }

        var data = await query
            .Skip(request.Start)
            .Take(request.Length)
            .ToListAsync();

        return new JsonResult(new
        {
            draw = request.Draw,
            recordsTotal = totalRecords,
            recordsFiltered = totalRecords,
            data = data.Select(x => new
            {
                id = x.Id,
                unit_area = x.UnitArea,
                type = x.Type,
                tag_number = x.TagNumber,
                last_update = x.UpdatedAt.ToString("yyyy-MM-ddTHH:mm:ss"),
                status = GetStatusBadge(x.Status),
                total_issue = x.TotalIssue,
                total_repair = x.TotalRepair,
                progress_repair = Math.Round(x.ProgressRepair,1)
            })
        });
    }
    private string GetStatusBadge(int status)
    {
        if (status == 3){
            return "<span class='badge bg-dark'>No Install Ready To Use</span>";
        }
        else if (status == 2){
            return "<span class='badge bg-success'>Running</span>";
        }else if(status== 0){
            return "<span class='badge bg-dark'>Not Running</span>";
        }else{
            return "<span class='badge bg-dark'>Idle</span>";
        }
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
        public string? Status { get; set; }
    }

    public class Search
    {
        public string Value { get; set; } = string.Empty;
    }

    public class Order
    {
        public int Column { get; set; }
        public string? Dir { get; set; }
    }
}
