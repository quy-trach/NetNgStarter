namespace NetNgStarter.Domain.Accounts;

public partial class UserRole
{
    public long AppUserId { get; set; }

    public int RoleId { get; set; }

    public DateTime AssignedAt { get; set; }

    public long? AssignedByUserId { get; set; }

    public virtual AppUser AppUser { get; set; } = null!;

    public virtual AppUser? AssignedByUser { get; set; }

    public virtual Role Role { get; set; } = null!;
}
