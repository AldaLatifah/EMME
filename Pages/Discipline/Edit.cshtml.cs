using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Velex.Data;
using Velex.Models;
using Velex.Helpers;

namespace Velex.Pages.Discipline;

[AuthorizeRole(1)]
public class EditModel : BaseAuthModel
{
    private readonly AppDbContext _db;
    public EditModel(AppDbContext db) { _db = db; }

    [BindProperty]
    public Velex.Models.Discipline Item { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (id <= 0) return RedirectToPage("/Discipline/Index");
        var entity = await _db.Disciplines.FindAsync(id);
        if (entity == null) return RedirectToPage("/Discipline/Index");
        Item = entity;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var name = Item?.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            ModelState.AddModelError("Item.Name", "Discipline name is required");
        }
        else
        {
            var exists = _db.Disciplines.Any(d => d.Name.Trim() == name && d.Id != id);
            if (exists)
            {
                ModelState.AddModelError("Item.Name", "Discipline name already exists");
            }
        }

        if (!ModelState.IsValid) return Page();
        if (id <= 0) return RedirectToPage("/Discipline/Index");
        var entity = await _db.Disciplines.FindAsync(id);
        if (entity == null) return RedirectToPage("/Discipline/Index");
        entity.Name = name ?? Item.Name;
        entity.UpdatedAt = System.DateTime.UtcNow;
        entity.UpdatedBy = CurrentUser.Id;
        await _db.SaveChangesAsync();
        return RedirectToPage("/Discipline/Index");
    }
}
