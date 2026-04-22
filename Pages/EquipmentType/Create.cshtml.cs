using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Velex.Data;
using Velex.Helpers;

namespace Velex.Pages.EquipmentType;

[AuthorizeRole(1)]
public class CreateModel : BaseAuthModel
{
    private readonly AppDbContext _db;
    public CreateModel(AppDbContext db) { _db = db; }

    [BindProperty]
    public Velex.Models.EquipmentType Item { get; set; } = new();

    public List<SelectListItem> DisciplineOptions { get; private set; } = new();

    private void LoadDisciplineOptions(int? selected = null)
    {
        var all = _db.Disciplines.OrderBy(x => x.Name).ToList();
        DisciplineOptions = all.Select(d => new SelectListItem
        {
            Value = d.Id.ToString(),
            Text = d.Name,
            Selected = selected.HasValue && d.Id == selected.Value
        }).ToList();
    }

    public IActionResult OnGet()
    {
        LoadDisciplineOptions(Item?.DisciplineId);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (Item != null)
        {
            Item.Name = Item.Name?.Trim() ?? string.Empty;
        }

        if (_db.EquipmentTypes.Any(x => x.Name == Item.Name && x.DisciplineId == Item.DisciplineId && x.DeletedAt == System.DateTime.MinValue))
        {
            ModelState.AddModelError("Item.Name", "Name already exists.");
        }

        if (!ModelState.IsValid)
        {
            LoadDisciplineOptions(Item?.DisciplineId);
            return Page();
        }

        Item.CreatedAt = System.DateTime.UtcNow;
        Item.UpdatedAt = System.DateTime.UtcNow;
        Item.CreatedBy = CurrentUser.Id;
        Item.UpdatedBy = CurrentUser.Id;
        Item.DeletedAt = System.DateTime.MinValue;
        _db.EquipmentTypes.Add(Item);

        await _db.SaveChangesAsync();
        return RedirectToPage("/EquipmentType/Index");
    }
}
