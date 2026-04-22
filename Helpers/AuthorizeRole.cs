using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Velex.Helpers;

public class AuthorizeRole : Attribute, IPageFilter
{
    private readonly int[] _allowedRoles;

    public AuthorizeRole(params int[] roles)
    {
        _allowedRoles = roles;
    }

    public void OnPageHandlerSelected(PageHandlerSelectedContext context) { }

    public void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        var user = SessionHelper.GetUserSession(context.HttpContext);

        if (user == null)
        {
            context.Result = new RedirectToPageResult("/Account/Login");
            return;
        }

        if (!_allowedRoles.Contains(user.Role))
        {
            context.Result = new RedirectToPageResult("/Dashboard/Index");
            return;
        }
    }

    public void OnPageHandlerExecuted(PageHandlerExecutedContext context) { }
}
