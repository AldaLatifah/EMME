using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Reflection.PortableExecutable;
using Velex.Data;
using Velex.Helpers;
using Velex.Models;
using System.DirectoryServices;
using System.DirectoryServices.AccountManagement;

namespace Velex.Pages.Account
{
    public class LoginModel : PageModel
    {
        private readonly AppDbContext _db;


        public LoginModel(AppDbContext db)
        {
            _db = db;
        }

        [BindProperty]
        public string Email { get; set; }

        [BindProperty]
        public string Password { get; set; }

        public void OnGet()
        {
            SessionHelper.ClearUserSession(HttpContext);
        }

        private bool AuthenticateUser(string email, string password)
        {
            try
            {
                var username = email.Split('@')[0];
                string userLogin = $"{username}@pertamina.com";

                using (var entry = new System.DirectoryServices.DirectoryEntry("LDAP://DC=pertamina,DC=com", userLogin, password))
                {
                    using (var searcher = new DirectorySearcher(entry))
                    {
                        searcher.Filter = $"(userPrincipalName={userLogin})";
                        var result = searcher.FindOne();

                        return result != null;
                    }
                }
            }
            catch
            {
                return false;
            }
        }
        public async Task<IActionResult> OnPost()
        {
            try
            {
                var email = Email?.Trim();
                var password = Password;

                Console.WriteLine("Email: " + email);
                Console.WriteLine("Password Length: " + (password?.Length ?? 0));

                if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                {
                    return new JsonResult(new
                    {
                        success = false,
                        message = "Email dan password harus diisi."
                    });
                }

                var user = await _db.Users
                    .Include(u => u.Discipline)
                    .Include(u => u.MaintenanceArea)
                    .FirstOrDefaultAsync(u => u.Email == email);

                if (user == null)
                {
                    return new JsonResult(new
                    {
                        success = false,
                        message = "Akun belum terdaftar."
                    });
                }

                bool isLocalUser = !string.IsNullOrWhiteSpace(user.Password);

                if (isLocalUser)
                {
                    if (!PasswordHasher.VerifyPassword(password, user.Password))
                    {
                        return new JsonResult(new
                        {
                            success = false,
                            message = "Password salah."
                        });
                    }
                }
                else
                {
                    if (!AuthenticateUser(email, password))
                    {
                        return new JsonResult(new
                        {
                            success = false,
                            message = "Login AD gagal."
                        });
                    }
                }

                if (!user.Status)
                {
                    return new JsonResult(new
                    {
                        success = false,
                        message = "Akun tidak aktif."
                    });
                }

                SessionHelper.SetUserSession(HttpContext, user);

                return new JsonResult(new
                {
                    success = true,
                    redirectUrl = "/"
                });
            }
            catch (Exception ex)
            {
                return new JsonResult(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }
    }
}
