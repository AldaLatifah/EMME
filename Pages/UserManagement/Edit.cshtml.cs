using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Velex.Data;
using Velex.Models;
using Velex.Helpers;

namespace Velex.Pages.UserManagement;

[AuthorizeRole(1)]
public class EditModel : BaseAuthModel
{
    private readonly AppDbContext _db;
    public EditModel(AppDbContext db) { _db = db; }

    [BindProperty]
    public User Item { get; set; } = new();

    [BindProperty]
    public string? NewPassword { get; set; }

    public SelectList RoleOptions { get; private set; } = default!;
    public SelectList MaintenanceAreaOptions { get; private set; } = default!;
    public SelectList DisciplineOptions { get; private set; } = default!;

    private void LoadOptions()
    {
        RoleOptions = new SelectList(new[]
        {
            new { Id = UserRoles.ADMIN, Name = "ADMIN" },
            new { Id = UserRoles.SPV, Name = "SPV" },
            new { Id = UserRoles.SH, Name = "SH" },
            new { Id = UserRoles.STAFF, Name = "STAFF" },
            new { Id = UserRoles.MANAGER, Name = "MANAGER" },
        }, "Id", "Name");

        MaintenanceAreaOptions = new SelectList(_db.MaintenanceAreas.OrderBy(x => x.Name).ToList(), "Id", "Name");
        DisciplineOptions = new SelectList(_db.Disciplines.OrderBy(x => x.Name).ToList(), "Id", "Name");
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        LoadOptions();
        var entity = await _db.Users.FindAsync(id);
        if (entity == null) return RedirectToPage("/UserManagement/Index");
        Item = entity;
        NewPassword = string.Empty;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        LoadOptions();
        ModelState.Remove("Item.Password");
        ModelState.Remove("NewPassword");
        if (!ModelState.IsValid) return Page();

        var entity = await _db.Users.FindAsync(id);
        if (entity == null) return RedirectToPage("/UserManagement/Index");

        entity.Name = Item.Name;
        entity.Email = Item.Email;
        entity.Role = Item.Role;
        entity.MaintenanceAreaId = Item.MaintenanceAreaId;
        entity.DisciplineId = Item.DisciplineId;
        entity.Status = Item.Status;

        if (!string.IsNullOrWhiteSpace(NewPassword))
        {
            if (!PasswordHasher.VerifyPassword(NewPassword, entity.Password))
            {
                entity.Password = PasswordHasher.HashPassword(NewPassword);
            }
        }

        entity.UpdatedAt = System.DateTime.UtcNow;
        entity.UpdatedBy = 0;

        await _db.SaveChangesAsync();
        return RedirectToPage("/UserManagement/Index");
    }
}
