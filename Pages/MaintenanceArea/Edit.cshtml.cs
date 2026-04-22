using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Velex.Data;
using Velex.Helpers;

namespace Velex.Pages.MaintenanceArea;

[AuthorizeRole(1)]
public class EditModel : BaseAuthModel
{
    private readonly AppDbContext _db;
    public EditModel(AppDbContext db) { _db = db; }

    [BindProperty]
    public Velex.Models.MaintenanceArea Item { get; set; } = new();

    [BindProperty]
    public List<int> SelectedUnitAreaIds { get; set; } = new();

    public List<SelectListItem> UnitAreaOptions { get; private set; } = new();

    private void LoadUnitAreaOptions(List<int>? selected = null)
    {
        var all = _db.UnitAreas.OrderBy(x => x.Code).ToList();
        UnitAreaOptions = all.Select(x => new SelectListItem
        {
            Value = x.Id.ToString(),
            Text = string.IsNullOrWhiteSpace(x.Code) ? x.Name : $"{x.Code} - {x.Name}",
            Selected = selected != null && selected.Contains(x.Id)
        }).ToList();
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (id <= 0) return RedirectToPage("/MaintenanceArea/Index");
        var entity = await _db.MaintenanceAreas.FindAsync(id);
        if (entity == null) return RedirectToPage("/MaintenanceArea/Index");
        Item = entity;
        var selected = _db.MAUnitAreas.Where(x => x.MaintenanceAreaId == id).Select(x => x.UnitAreaId).ToList();
        SelectedUnitAreaIds = selected;
        LoadUnitAreaOptions(selected);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (SelectedUnitAreaIds == null || SelectedUnitAreaIds.Count == 0)
        {
            var posted = Request.Form[nameof(SelectedUnitAreaIds)];
            if (posted.Count > 0)
            {
                var resolved = new List<int>();
                foreach (var val in posted)
                {
                    if (!string.IsNullOrWhiteSpace(val))
                    {
                        foreach (var token in val.Split(',', StringSplitOptions.RemoveEmptyEntries))
                        {
                            if (int.TryParse(token, out var idVal)) resolved.Add(idVal);
                        }
                    }
                }
                if (resolved.Count > 0) SelectedUnitAreaIds = resolved;
            }

            if (SelectedUnitAreaIds == null || SelectedUnitAreaIds.Count == 0)
            {
                ModelState.AddModelError(nameof(SelectedUnitAreaIds), "Please select at least one Unit Area");
            }
        }

        if (!ModelState.IsValid)
        {
            LoadUnitAreaOptions(SelectedUnitAreaIds);
            return Page();
        }

        if (id <= 0) return RedirectToPage("/MaintenanceArea/Index");

        var validUnitIds = _db.UnitAreas
            .Where(u => SelectedUnitAreaIds.Contains(u.Id))
            .Select(u => u.Id)
            .ToList();

        var entity = await _db.MaintenanceAreas.FindAsync(id);
        if (entity == null) return RedirectToPage("/MaintenanceArea/Index");
        entity.Name = Item.Name;
        entity.UpdatedAt = System.DateTime.UtcNow;
        entity.UpdatedBy = CurrentUser.Id;

        var existing = _db.MAUnitAreas.Where(x => x.MaintenanceAreaId == id).ToList();
        var existingIds = existing.Select(x => x.UnitAreaId).ToHashSet();
        var targetIds = validUnitIds.ToHashSet();

        var toRemove = existing.Where(x => !targetIds.Contains(x.UnitAreaId)).ToList();
        var toAdd = targetIds.Where(x => !existingIds.Contains(x)).ToList();

        if (toRemove.Count > 0)
        {
            _db.MAUnitAreas.RemoveRange(toRemove);
        }
        foreach (var uaId in toAdd)
        {
            _db.MAUnitAreas.Add(new Velex.Models.MAUnitArea
            {
                MaintenanceAreaId = id,
                UnitAreaId = uaId,
                CreatedAt = System.DateTime.UtcNow,
                UpdatedAt = System.DateTime.UtcNow,
                CreatedBy = CurrentUser.Id,
                UpdatedBy = CurrentUser.Id
            });
        }

        await _db.SaveChangesAsync();
        return RedirectToPage("/MaintenanceArea/Index");
    }
}
