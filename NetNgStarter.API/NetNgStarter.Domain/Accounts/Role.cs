namespace NetNgStarter.Domain.Accounts;

public partial class Role
{
    public int RoleId { get; set; }

    public string RoleCode { get; set; } = null!;

    public string RoleName { get; set; } = null!;

    public string? Description { get; set; }

    public bool IsSystemRole { get; set; }

    public bool IsActive { get; set; }

    public int DisplayOrder { get; set; }

    public DateTime CreatedAt { get; set; }

    public long? CreatedByUserId { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedByUserId { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual AppUser? CreatedByUser { get; set; }

    public virtual AppUser? UpdatedByUser { get; set; }

    public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}
