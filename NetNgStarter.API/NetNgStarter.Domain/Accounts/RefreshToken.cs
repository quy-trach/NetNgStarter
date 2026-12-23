namespace NetNgStarter.Domain.Accounts;

public partial class RefreshToken
{
    public long RefreshTokenId { get; set; }

    public long AppUserId { get; set; }

    public string TokenHash { get; set; } = null!;

    public Guid FamilyId { get; set; }

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public string? CreatedByIp { get; set; }

    public string? UserAgent { get; set; }

    public DateTime? RevokedAtUtc { get; set; }

    public string? RevokedReason { get; set; }

    public string? ReplacedByTokenHash { get; set; }

    public virtual AppUser AppUser { get; set; } = null!;
}
