using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Velex.Data;
using Velex.Helpers;

namespace Velex.Pages.MaintenanceArea;

public class IndexModel : BaseAuthModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) { _db = db; }

    public List<Row> Items { get; private set; } = new();

    public class Row
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public List<string> Codes { get; set; } = new();
    }

    public void OnGet()
    {
        Items = _db.MaintenanceAreas
            .Select(ma => new Row
            {
                Id = ma.Id,
                Name = ma.Name,
                Codes = _db.MAUnitAreas
                    .Where(link => link.MaintenanceAreaId == ma.Id)
                    .Join(_db.UnitAreas, link => link.UnitAreaId, ua => ua.Id, (link, ua) => ua.Code)
                    .OrderBy(c => c)
                    .ToList()
            })
            .OrderBy(x => x.Name)
            .ToList();
    }

    public async Task<IActionResult> OnPostDelete(int id)
    {
        var ma = await _db.MaintenanceAreas.FindAsync(id);
        if (ma != null)
        {
            var links = _db.MAUnitAreas.Where(x => x.MaintenanceAreaId == id).ToList();
            if (links.Count > 0)
            {
                _db.MAUnitAreas.RemoveRange(links);
            }
            _db.MaintenanceAreas.Remove(ma);
            await _db.SaveChangesAsync();
        }
        return RedirectToPage();
    }
}
