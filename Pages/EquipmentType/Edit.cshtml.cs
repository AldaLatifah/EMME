using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Velex.Data;
using Velex.Helpers;

namespace Velex.Pages.EquipmentType;

[AuthorizeRole(1)]
public class EditModel : BaseAuthModel
{
    private readonly AppDbContext _db;
    public EditModel(AppDbContext db) { _db = db; }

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

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (id <= 0) return RedirectToPage("/EquipmentType/Index");
        var entity = await _db.EquipmentTypes.FindAsync(id);
        if (entity == null) return RedirectToPage("/EquipmentType/Index");
        Item = entity;
        LoadDisciplineOptions(Item?.DisciplineId);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (Item != null)
        {
            Item.Name = Item.Name?.Trim() ?? string.Empty;
        }

        if (_db.EquipmentTypes.Any(x => x.Name == Item.Name && x.DisciplineId == Item.DisciplineId && x.Id != id && x.DeletedAt == System.DateTime.MinValue))
        {
            ModelState.AddModelError("Item.Name", "Name already exists.");
        }

        if (!ModelState.IsValid)
        {
            LoadDisciplineOptions(Item?.DisciplineId);
            return Page();
        }
        if (id <= 0) return RedirectToPage("/EquipmentType/Index");
        var entity = await _db.EquipmentTypes.FindAsync(id);
        if (entity == null) return RedirectToPage("/EquipmentType/Index");
        entity.Name = Item.Name;
        entity.DisciplineId = Item.DisciplineId;
        entity.Status = Item.Status;
        entity.UpdatedAt = System.DateTime.UtcNow;
        entity.UpdatedBy = CurrentUser.Id;
        await _db.SaveChangesAsync();
        return RedirectToPage("/EquipmentType/Index");
    }
}
