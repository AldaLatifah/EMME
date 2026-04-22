using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Velex.Data;
using Velex.Models;
using Velex.Helpers;
using System;

namespace Velex.Pages.UserManagement;

[AuthorizeRole(1)]
public class IndexModel : BaseAuthModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) { _db = db; }

    public void OnGet()
    {
    }

    public async Task<JsonResult> OnPostLoadDataAsync([FromBody] DataTableRequest request)
    {
        var query = from u in _db.Users
                    join m in _db.MaintenanceAreas on u.MaintenanceAreaId equals m.Id into mm
                    from m in mm.DefaultIfEmpty()
                    join d in _db.Disciplines on u.DisciplineId equals d.Id into dd
                    from d in dd.DefaultIfEmpty()
                    select new
                    {
                        u.Id,
                        u.Name,
                        u.Email,
                        u.Role,
                        MaintenanceAreaName = m != null ? m.Name : "",
                        DisciplineName = d != null ? d.Name : "",
                        u.Status
                    };

        if (!string.IsNullOrEmpty(request.Search?.Value))
        {
            var search = request.Search.Value.ToLower();
            query = query.Where(x =>
                x.Name.ToLower().Contains(search) ||
                x.Email.ToLower().Contains(search) ||
                x.MaintenanceAreaName.ToLower().Contains(search) ||
                x.DisciplineName.ToLower().Contains(search)
            );
        }

        var totalRecords = await query.CountAsync();

        if (request.Order != null && request.Order.Count > 0)
        {
            var order = request.Order[0];
            var asc = order.Dir == "asc";

            query = order.Column switch
            {
                0 => asc ? query.OrderBy(x => x.Name) : query.OrderByDescending(x => x.Name),
                1 => asc ? query.OrderBy(x => x.Email) : query.OrderByDescending(x => x.Email),
                2 => asc ? query.OrderBy(x => x.Role) : query.OrderByDescending(x => x.Role),
                3 => asc ? query.OrderBy(x => x.MaintenanceAreaName) : query.OrderByDescending(x => x.MaintenanceAreaName),
                4 => asc ? query.OrderBy(x => x.DisciplineName) : query.OrderByDescending(x => x.DisciplineName),
                5 => asc ? query.OrderBy(x => x.Status) : query.OrderByDescending(x => x.Status),
                _ => query.OrderBy(x => x.Name)
            };
        }
        else
        {
            query = query.OrderBy(x => x.Name);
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
                name = x.Name,
                email = x.Email,
                role = UserRoles.ToText(x.Role),
                maintenance_area = x.MaintenanceAreaName,
                discipline = x.DisciplineName,
                status = x.Status
            })
        });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var entity = await _db.Users.FindAsync(id);
        if (entity != null)
        {
            _db.Users.Remove(entity);
            await _db.SaveChangesAsync();
            return new JsonResult(new { success = true });
        }
        return new JsonResult(new { success = false, message = "User not found" });
    }

    public class DataTableRequest
    {
        public int Draw { get; set; }
        public int Start { get; set; }
        public int Length { get; set; }
        public Search Search { get; set; }
        public List<Order> Order { get; set; }
    }

    public class Search
    {
        public string Value { get; set; }
    }

    public class Order
    {
        public int Column { get; set; }
        public string Dir { get; set; }
    }
}
