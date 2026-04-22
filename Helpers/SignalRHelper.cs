using Velex.Models;

public static class NotificationRoleMapper
{
    public static List<int> GetRecipientRoles(int actorRole)
    {
        return actorRole switch
        {
            UserRoles.STAFF => new() { UserRoles.SPV },
            UserRoles.SPV => new() { UserRoles.STAFF, UserRoles.SH },
            UserRoles.SH => new() { UserRoles.STAFF, UserRoles.SPV, UserRoles.MANAGER },
            UserRoles.MANAGER => new()
            {
                UserRoles.STAFF,
                UserRoles.SPV,
                UserRoles.SH
            },
            _ => new()
        };
    }
}
