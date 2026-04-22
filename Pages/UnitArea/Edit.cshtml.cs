using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Velex.Data;
using Velex.Helpers;

namespace Velex.Pages.UnitArea;

[AuthorizeRole(1)]
public class EditModel : BaseAuthModel
{
    private readonly AppDbContext _db;
    public EditModel(AppDbContext db) { _db = db; }

    [BindProperty]
    public Velex.Models.UnitArea Item { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (id <= 0) return RedirectToPage("/UnitArea/Index");
        var entity = await _db.UnitAreas.FindAsync(id);
        if (entity == null) return RedirectToPage("/UnitArea/Index");
        Item = entity;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var code = Item?.Code?.Trim();
        if (string.IsNullOrWhiteSpace(code))
        {
            ModelState.AddModelError("Item.Code", "Unit Area code is required");
        }
        else
        {
            var codeExists = _db.UnitAreas.Any(u => u.Code.Trim() == code && u.Id != id);
            if (codeExists)
            {
                ModelState.AddModelError("Item.Code", "Unit Area code already exists");
            }
        }

        var name = Item?.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            ModelState.AddModelError("Item.Name", "Unit Area name is required");
        }
        else
        {
            var nameExists = _db.UnitAreas.Any(u => u.Name.Trim() == name && u.Id != id);
            if (nameExists)
            {
                ModelState.AddModelError("Item.Name", "Unit Area name already exists");
            }
        }

        if (!ModelState.IsValid) return Page();
        if (id <= 0) return RedirectToPage("/UnitArea/Index");
        var entity = await _db.UnitAreas.FindAsync(id);
        if (entity == null) return RedirectToPage("/UnitArea/Index");
        entity.Code = code ?? Item.Code;
        entity.Name = name ?? Item.Name;
        entity.Status = Item.Status;
        entity.UpdatedAt = System.DateTime.UtcNow;
        entity.UpdatedBy = CurrentUser.Id;
        await _db.SaveChangesAsync();
        return RedirectToPage("/UnitArea/Index");
    }
}
