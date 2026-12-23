namespace NetNgStarter.Domain.Accounts;

public partial class UserFunctionPermission
{
    public long AppUserId { get; set; }

    public int FunctionId { get; set; }

    public bool CanView { get; set; }

    public bool CanCreate { get; set; }

    public bool CanUpdate { get; set; }

    public bool CanDelete { get; set; }

    public bool CanExport { get; set; }

    public bool CanExportPdf { get; set; }

    public DateTime AssignedAt { get; set; }

    public long? AssignedByUserId { get; set; }

    public virtual AppUser AppUser { get; set; } = null!;

    public virtual Function Function { get; set; } = null!;

    public virtual AppUser? AssignedByUser { get; set; }
}
