using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Velex.Helpers;
using Velex.Models;

namespace Velex.Helpers
{
    public abstract class BaseAuthModel : PageModel
    {
        public User? CurrentUser => SessionHelper.GetUserSession(HttpContext);
        public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
        {
            base.OnPageHandlerExecuting(context);

            if (!SessionHelper.IsLoggedIn(HttpContext))
            {
                context.Result = new RedirectToPageResult("/Account/Login");
            }
        }
    }
}
