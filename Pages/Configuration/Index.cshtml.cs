using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Velex.Data;
using Velex.Models;
using Velex.Helpers;

namespace Velex.Pages.Configuration;

[AuthorizeRole(1)]
public class IndexModel : BaseAuthModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) { _db = db; }

    [BindProperty]
    public Velex.Models.Configuration Item { get; set; } = new();

    public void OnGet()
    {
        var existing = _db.Configurations.OrderBy(x => x.Id).FirstOrDefault();
        if (existing != null)
        {
            Item = existing;
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        var existing = _db.Configurations.OrderBy(x => x.Id).FirstOrDefault();

        if (existing == null)
        {
            Item.UpdatedAt = System.DateTime.UtcNow;
            Item.UpdatedBy = CurrentUser.Id;
            _db.Configurations.Add(Item);
        }
        else
        {
            existing.DueDateMapping = Item.DueDateMapping;
            existing.UpdatedAt = System.DateTime.UtcNow;
            existing.UpdatedBy = CurrentUser.Id;
        }

        await _db.SaveChangesAsync();
        return RedirectToPage("/Configuration/Index");
    }
}
