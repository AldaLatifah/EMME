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
public class CreateModel : BaseAuthModel
{
    private readonly AppDbContext _db;
    public CreateModel(AppDbContext db) { _db = db; }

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

    public IActionResult OnGet()
    {
        LoadUnitAreaOptions();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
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
                            if (int.TryParse(token, out var id)) resolved.Add(id);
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

        var validUnitIds = _db.UnitAreas
            .Where(u => SelectedUnitAreaIds.Contains(u.Id))
            .Select(u => u.Id)
            .ToList();

        Item.CreatedAt = System.DateTime.UtcNow;
        Item.UpdatedAt = System.DateTime.UtcNow;
        Item.CreatedBy = CurrentUser.Id;
        Item.UpdatedBy = CurrentUser.Id;
        _db.MaintenanceAreas.Add(Item);
        await _db.SaveChangesAsync();

        var newId = Item.Id;
        foreach (var uaId in validUnitIds)
        {
            _db.MAUnitAreas.Add(new Velex.Models.MAUnitArea
            {
                MaintenanceAreaId = newId,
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
