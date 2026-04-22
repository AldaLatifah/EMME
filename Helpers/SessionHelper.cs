using Microsoft.AspNetCore.Http;
using Velex.Models;

namespace Velex.Helpers
{
    public static class SessionKeys
    {
        public const string UserId = "SESSION_USER_ID";
        public const string UserName = "SESSION_USER_NAME";
        public const string UserEmail = "SESSION_USER_EMAIL";
        public const string UserRole = "SESSION_USER_ROLE";
        public const string UserDiscipline = "SESSION_USER_DISCIPLINE";
        public const string UserMA = "SESSION_USER_MA";
        public const string UserDisciplineName = "SESSION_USER_DISCIPLINE_NAME";
        public const string UserMAName = "SESSION_USER_MA_NAME";

    }

    public static class SessionHelper
    {
        public static bool IsLoggedIn(HttpContext ctx)
        {
            return ctx.Session.TryGetValue(SessionKeys.UserId, out _);
        }

        public static void SetUserSession(HttpContext ctx, User user)
        {
            if (user == null) return;

            ctx.Session.SetInt32(SessionKeys.UserId, user.Id);
            ctx.Session.SetString(SessionKeys.UserName, user.Name ?? string.Empty);
            ctx.Session.SetString(SessionKeys.UserEmail, user.Email ?? string.Empty);
            ctx.Session.SetInt32(SessionKeys.UserRole, user.Role);

            if (user.DisciplineId.HasValue)
            {
                ctx.Session.SetInt32(SessionKeys.UserDiscipline, user.DisciplineId.Value);
                ctx.Session.SetString(SessionKeys.UserDisciplineName, user.Discipline?.Name ?? "");
            }
            else
            {
                ctx.Session.Remove(SessionKeys.UserDiscipline);
                ctx.Session.Remove(SessionKeys.UserDisciplineName);
            }

            if (user.MaintenanceAreaId.HasValue)
            {
                ctx.Session.SetInt32(SessionKeys.UserMA, user.MaintenanceAreaId.Value);
                ctx.Session.SetString(SessionKeys.UserMAName, user.MaintenanceArea?.Name ?? "");
            }
            else
            {
                ctx.Session.Remove(SessionKeys.UserMA);
                ctx.Session.Remove(SessionKeys.UserMAName);
            }
        }

        public static User? GetUserSession(HttpContext ctx)
        {
            if (!IsLoggedIn(ctx)) return null;

            var user = new User
            {
                Id = ctx.Session.GetInt32(SessionKeys.UserId) ?? 0,
                Name = ctx.Session.GetString(SessionKeys.UserName) ?? string.Empty,
                Email = ctx.Session.GetString(SessionKeys.UserEmail) ?? string.Empty,
                Role = ctx.Session.GetInt32(SessionKeys.UserRole) ?? 0,
                DisciplineId = ctx.Session.GetInt32(SessionKeys.UserDiscipline),
                MaintenanceAreaId = ctx.Session.GetInt32(SessionKeys.UserMA),

                Discipline = new Discipline
                {
                    Name = ctx.Session.GetString(SessionKeys.UserDisciplineName) ?? ""
                },
                MaintenanceArea = new MaintenanceArea
                {
                    Name = ctx.Session.GetString(SessionKeys.UserMAName) ?? ""
                }
            };

            return user;
        }

        public static void ClearUserSession(HttpContext ctx)
        {
            ctx.Session.Remove(SessionKeys.UserId);
            ctx.Session.Remove(SessionKeys.UserName);
            ctx.Session.Remove(SessionKeys.UserEmail);
            ctx.Session.Remove(SessionKeys.UserRole);
            ctx.Session.Remove(SessionKeys.UserDiscipline);
            ctx.Session.Remove(SessionKeys.UserMA);
            ctx.Session.Remove(SessionKeys.UserDisciplineName);
            ctx.Session.Remove(SessionKeys.UserMAName);
        }
    }
}
