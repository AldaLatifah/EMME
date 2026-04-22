using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Velex.Data;
using Velex.Helpers;

namespace Velex.Pages.UnitArea;

[AuthorizeRole(1)]
public class CreateModel : BaseAuthModel
{
    private readonly AppDbContext _db;
    public CreateModel(AppDbContext db) { _db = db; }

    [BindProperty]
    public Velex.Models.UnitArea Item { get; set; } = new();

    public IActionResult OnGet()
    {
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var code = Item?.Code?.Trim();
        if (string.IsNullOrWhiteSpace(code))
        {
            ModelState.AddModelError("Item.Code", "Unit Area code is required");
        }
        else
        {
            var codeExists = _db.UnitAreas.Any(u => u.Code.Trim() == code);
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
            var exists = _db.UnitAreas.Any(u => u.Name.Trim() == name);
            if (exists)
            {
                ModelState.AddModelError("Item.Name", "Unit Area name already exists");
            }
        }

        if (!ModelState.IsValid) return Page();

        Item.Code = code ?? Item.Code;
        Item.Name = name ?? Item.Name;
        Item.CreatedAt = System.DateTime.UtcNow;
        Item.UpdatedAt = System.DateTime.UtcNow;
        Item.CreatedBy = CurrentUser.Id;
        Item.UpdatedBy = CurrentUser.Id;
        Item.DeletedAt = System.DateTime.MinValue;
        _db.UnitAreas.Add(Item);

        await _db.SaveChangesAsync();
        return RedirectToPage("/UnitArea/Index");
    }
}
