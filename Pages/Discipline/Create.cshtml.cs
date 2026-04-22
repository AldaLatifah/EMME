using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Velex.Data;
using Velex.Models;
using Velex.Helpers;

namespace Velex.Pages.Discipline;

[AuthorizeRole(1)]
public class CreateModel : BaseAuthModel
{
    private readonly AppDbContext _db;
    public CreateModel(AppDbContext db) { _db = db; }

    [BindProperty]
    public Velex.Models.Discipline Item { get; set; } = new();

    public IActionResult OnGet()
    {
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var name = Item?.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            ModelState.AddModelError("Item.Name", "Discipline name is required");
        }
        else
        {
            var exists = _db.Disciplines.Any(d => d.Name.Trim() == name);
            if (exists)
            {
                ModelState.AddModelError("Item.Name", "Discipline name already exists");
            }
        }

        if (!ModelState.IsValid) return Page();

        Item.Name = name ?? Item.Name;
        Item.CreatedAt = System.DateTime.UtcNow;
        Item.UpdatedAt = System.DateTime.UtcNow;
        Item.CreatedBy = CurrentUser.Id;
        Item.UpdatedBy = CurrentUser.Id;
        _db.Disciplines.Add(Item);

        await _db.SaveChangesAsync();
        return RedirectToPage("/Discipline/Index");
    }
}
