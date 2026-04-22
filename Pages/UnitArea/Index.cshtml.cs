using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Velex.Data;
using Velex.Helpers;
using Velex.Models;

namespace Velex.Pages.UnitArea;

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
        var query = _db.UnitAreas.AsQueryable();

        if (!string.IsNullOrEmpty(request.Search?.Value))
        {
            var search = request.Search.Value.ToLower();
            query = query.Where(x =>
                x.Code.ToLower().Contains(search) ||
                x.Name.ToLower().Contains(search)
            );
        }

        var totalRecords = await query.CountAsync();

        if (request.Order != null && request.Order.Count > 0)
        {
            var order = request.Order[0];
            var asc = order.Dir == "asc";
            switch (order.Column)
            {
                case 0:
                    query = asc ? query.OrderBy(x => x.Code) : query.OrderByDescending(x => x.Code);
                    break;
                case 1:
                    query = asc ? query.OrderBy(x => x.Name) : query.OrderByDescending(x => x.Name);
                    break;
                case 2:
                    query = asc ? query.OrderBy(x => x.Status) : query.OrderByDescending(x => x.Status);
                    break;
            }
        }
        else
        {
            query = query.OrderBy(x => x.Code);
        }

        var data = await query
            .Skip(request.Start)
            .Take(request.Length)
            .Select(x => new
            {
                x.Id,
                x.Code,
                x.Name,
                x.Status
            })
            .ToListAsync();

        return new JsonResult(new
        {
            draw = request.Draw,
            recordsTotal = totalRecords,
            recordsFiltered = totalRecords,
            data
        });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var entity = await _db.UnitAreas.FindAsync(id);
        if (entity != null)
        {
            _db.UnitAreas.Remove(entity);
            await _db.SaveChangesAsync();
            return new JsonResult(new { success = true });
        }
        return new JsonResult(new { success = false, message = "Item not found" });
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
