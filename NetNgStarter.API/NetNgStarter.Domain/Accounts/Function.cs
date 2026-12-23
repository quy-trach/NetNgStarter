namespace NetNgStarter.Domain.Accounts;

public partial class Function
{
    public int FunctionId { get; set; }

    public int? ParentFunctionId { get; set; }

    public string FunctionCode { get; set; } = null!;

    public string NameVi { get; set; } = null!;

    public string NameEn { get; set; } = null!;

    public string FunctionType { get; set; } = null!;

    public string? Route { get; set; }

    public string? Icon { get; set; }

    public int DisplayOrder { get; set; }

    public bool IsSystemFunction { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public long? CreatedByUserId { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedByUserId { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual AppUser? CreatedByUser { get; set; }

    public virtual ICollection<Function> InverseParentFunction { get; set; } = new List<Function>();

    public virtual Function? ParentFunction { get; set; }

    public virtual ICollection<UserFunctionPermission> UserFunctionPermissions { get; set; } = new List<UserFunctionPermission>();

    public virtual AppUser? UpdatedByUser { get; set; }
}
