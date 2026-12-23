namespace NetNgStarter.Domain.Accounts;

public partial class AppUser
{
    public long AppUserId { get; set; }

    public string Username { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public string DisplayName { get; set; } = null!;

    public long? ParentUserId { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public long? CreatedByUserId { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedByUserId { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual AppUser? CreatedByUser { get; set; }

    public virtual AppUser? UpdatedByUser { get; set; }

    public virtual AppUser? ParentUser { get; set; }

    public virtual ICollection<AppUser> InverseCreatedByUser { get; set; } = new List<AppUser>();

    public virtual ICollection<AppUser> InverseUpdatedByUser { get; set; } = new List<AppUser>();

    public virtual ICollection<AppUser> InverseParentUser { get; set; } = new List<AppUser>();

    public virtual ICollection<Function> FunctionCreatedByUsers { get; set; } = new List<Function>();

    public virtual ICollection<Function> FunctionUpdatedByUsers { get; set; } = new List<Function>();

    public virtual ICollection<Role> RoleCreatedByUsers { get; set; } = new List<Role>();

    public virtual ICollection<Role> RoleUpdatedByUsers { get; set; } = new List<Role>();

    public virtual ICollection<UserRole> UserRoleAppUsers { get; set; } = new List<UserRole>();

    public virtual ICollection<UserRole> UserRoleAssignedByUsers { get; set; } = new List<UserRole>();

    public virtual ICollection<UserFunctionPermission> UserFunctionPermissions { get; set; } = new List<UserFunctionPermission>();

    public virtual ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
