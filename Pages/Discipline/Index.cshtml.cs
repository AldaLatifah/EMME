using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Velex.Data;
using Velex.Models;
using Velex.Helpers;

namespace Velex.Pages.Discipline;

[AuthorizeRole(1)]
public class IndexModel : BaseAuthModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) { _db = db; }

    public List<Velex.Models.Discipline> Items { get; private set; } = new();

    public void OnGet()
    {
        Items = _db.Disciplines.OrderBy(x => x.Name).ToList();
    }

    public async Task<IActionResult> OnPostDelete(int id)
    {
        var entity = await _db.Disciplines.FindAsync(id);
        if (entity != null)
        {
            _db.Disciplines.Remove(entity);
            await _db.SaveChangesAsync();
        }
        return RedirectToPage();
    }
}
