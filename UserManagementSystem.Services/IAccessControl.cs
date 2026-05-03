namespace UserManagementSystem.Services;

using UserManagementSystem.Domain;

public interface IAccessControl
{
    bool CanCreateUser(UserRole role);
    bool CanDeleteUser(UserRole role);
    bool CanUpdateUser(UserRole role);
    bool CanViewAllUsers(UserRole role);
}

public class DefaultAccessControl : IAccessControl
{
    public bool CanCreateUser(UserRole role)
    {
        // Only Admin and Moderator can create users
        return role is UserRole.Admin or UserRole.Moderator;
    }

    public bool CanDeleteUser(UserRole role)
    {
        // Only Admin can delete users
        return role == UserRole.Admin;
    }

    public bool CanUpdateUser(UserRole role)
    {
        // Everyone can update their own profile, but only Admin/Moderator can update others
        return true; // This should be checked at the service level with user ID
    }

    public bool CanViewAllUsers(UserRole role)
    {
        // Only Admin and Moderator can view all users
        return role is UserRole.Admin or UserRole.Moderator;
    }
}

public class RoleBasedAccessControl : IAccessControl
{
    private readonly Dictionary<UserRole, HashSet<string>> _permissions;

    public RoleBasedAccessControl()
    {
        _permissions = new Dictionary<UserRole, HashSet<string>>
        {
            { UserRole.Admin, new HashSet<string> { "create_user", "delete_user", "update_user", "view_all_users" } },
            { UserRole.Moderator, new HashSet<string> { "create_user", "update_user", "view_all_users" } },
            { UserRole.User, new HashSet<string> { } }
        };
    }

    public bool CanCreateUser(UserRole role) => HasPermission(role, "create_user");
    public bool CanDeleteUser(UserRole role) => HasPermission(role, "delete_user");
    public bool CanUpdateUser(UserRole role) => HasPermission(role, "update_user");
    public bool CanViewAllUsers(UserRole role) => HasPermission(role, "view_all_users");

    private bool HasPermission(UserRole role, string permission)
    {
        return _permissions.ContainsKey(role) && _permissions[role].Contains(permission);
    }
}
