using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Velex.Helpers;

namespace Velex.Pages.Account
{
    public class LogoutModel : PageModel
    {

        [ValidateAntiForgeryToken]
        public IActionResult OnPost()
        {

            SessionHelper.ClearUserSession(HttpContext);
            return new JsonResult(new
            {
                success = true,
                redirectUrl = Url.Page("/Account/Login")
            });
        }
    }
}
