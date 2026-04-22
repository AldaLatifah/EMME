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
public class CreateModel : BaseAuthModel
{
    private readonly AppDbContext _db;
    public CreateModel(AppDbContext db) { _db = db; }

    [BindProperty]
    public User Item { get; set; } = new();

    [BindProperty]
    public string? Password { get; set; }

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

    public IActionResult OnGet()
    {
        LoadOptions();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        LoadOptions();

        ModelState.Remove("Item.Password");

        //if (string.IsNullOrWhiteSpace(Password))
        //{
        //    ModelState.AddModelError(nameof(Password), "Password is required");
        //}

        if (!string.IsNullOrWhiteSpace(Password))
        {
            Item.Password = PasswordHasher.HashPassword(Password);
        }
        else
        {
            Item.Password = "";
        }

        if (!ModelState.IsValid) return Page();

        
        Item.CreatedAt = System.DateTime.UtcNow;
        Item.UpdatedAt = System.DateTime.UtcNow;
        Item.CreatedBy = 0;
        Item.UpdatedBy = 0;
        Item.DeletedAt = System.DateTime.MinValue;

        _db.Users.Add(Item);
        await _db.SaveChangesAsync();
        return RedirectToPage("/UserManagement/Index");
    }
}
