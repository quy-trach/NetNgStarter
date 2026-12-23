using NetNgStarter.Domain.Accounts;
using NetNgStarter.Domain.Security;

namespace NetNgStarter.Infrastructure.Data;

public partial class NetNgStarterDbContext : DbContext
{
    public NetNgStarterDbContext(DbContextOptions<NetNgStarterDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AppUser> AppUsers { get; set; }

    public virtual DbSet<Function> Functions { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<UserRole> UserRoles { get; set; }

    public virtual DbSet<UserFunctionPermission> UserFunctionPermissions { get; set; }

    public virtual DbSet<RefreshToken> RefreshTokens { get; set; }

    public virtual DbSet<AuditLog> AuditLogs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.HasKey(e => e.AppUserId);

            entity.HasIndex(e => e.Username, "UQ_AppUsers_Username").IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_AppUsers_CreatedAt");
            entity.Property(e => e.DisplayName).HasMaxLength(150);
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_AppUsers_IsActive");
            entity.Property(e => e.PasswordHash).HasMaxLength(255);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.UpdatedAt).HasPrecision(0);
            entity.Property(e => e.Username).HasMaxLength(100);

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.InverseCreatedByUser)
                .HasForeignKey(d => d.CreatedByUserId)
                .HasConstraintName("FK_AppUsers_CreatedBy");

            entity.HasOne(d => d.ParentUser).WithMany(p => p.InverseParentUser)
                .HasForeignKey(d => d.ParentUserId)
                .HasConstraintName("FK_AppUsers_Parent");

            entity.HasOne(d => d.UpdatedByUser).WithMany(p => p.InverseUpdatedByUser)
                .HasForeignKey(d => d.UpdatedByUserId)
                .HasConstraintName("FK_AppUsers_UpdatedBy");
        });

        modelBuilder.Entity<Function>(entity =>
        {
            entity.HasKey(e => e.FunctionId);

            entity.HasIndex(e => e.FunctionCode, "UQ_Functions_FunctionCode").IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Functions_CreatedAt");
            entity.Property(e => e.FunctionCode).HasMaxLength(100);
            entity.Property(e => e.FunctionType).HasMaxLength(20);
            entity.Property(e => e.Icon).HasMaxLength(50);
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_Functions_IsActive");
            entity.Property(e => e.NameEn).HasMaxLength(150);
            entity.Property(e => e.NameVi).HasMaxLength(150);
            entity.Property(e => e.Route).HasMaxLength(255);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.UpdatedAt).HasPrecision(0);

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.FunctionCreatedByUsers)
                .HasForeignKey(d => d.CreatedByUserId)
                .HasConstraintName("FK_Functions_CreatedBy");

            entity.HasOne(d => d.ParentFunction).WithMany(p => p.InverseParentFunction)
                .HasForeignKey(d => d.ParentFunctionId)
                .HasConstraintName("FK_Functions_Parent");

            entity.HasOne(d => d.UpdatedByUser).WithMany(p => p.FunctionUpdatedByUsers)
                .HasForeignKey(d => d.UpdatedByUserId)
                .HasConstraintName("FK_Functions_UpdatedBy");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.RoleId);

            entity.HasIndex(e => e.RoleCode, "UQ_Roles_RoleCode").IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Roles_CreatedAt");
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_Roles_IsActive");
            entity.Property(e => e.RoleCode).HasMaxLength(50);
            entity.Property(e => e.RoleName).HasMaxLength(100);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.UpdatedAt).HasPrecision(0);

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.RoleCreatedByUsers)
                .HasForeignKey(d => d.CreatedByUserId)
                .HasConstraintName("FK_Roles_CreatedBy");

            entity.HasOne(d => d.UpdatedByUser).WithMany(p => p.RoleUpdatedByUsers)
                .HasForeignKey(d => d.UpdatedByUserId)
                .HasConstraintName("FK_Roles_UpdatedBy");
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.HasKey(e => new { e.AppUserId, e.RoleId });

            entity.Property(e => e.AssignedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_UserRoles_AssignedAt");

            entity.HasOne(d => d.AppUser).WithMany(p => p.UserRoleAppUsers)
                .HasForeignKey(d => d.AppUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserRoles_AppUser");

            entity.HasOne(d => d.AssignedByUser).WithMany(p => p.UserRoleAssignedByUsers)
                .HasForeignKey(d => d.AssignedByUserId)
                .HasConstraintName("FK_UserRoles_AssignedBy");

            entity.HasOne(d => d.Role).WithMany(p => p.UserRoles)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserRoles_Role");
        });

        modelBuilder.Entity<UserFunctionPermission>(entity =>
        {
            entity.HasKey(e => new { e.AppUserId, e.FunctionId });

            entity.ToTable("UserFunctionPermissions");

            entity.Property(e => e.CanView).HasDefaultValue(true);
            entity.Property(e => e.CanCreate).HasDefaultValue(false);
            entity.Property(e => e.CanUpdate).HasDefaultValue(false);
            entity.Property(e => e.CanDelete).HasDefaultValue(false);
            entity.Property(e => e.CanExport).HasDefaultValue(false);
            entity.Property(e => e.CanExportPdf).HasDefaultValue(false);
            entity.Property(e => e.AssignedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.AppUser).WithMany(p => p.UserFunctionPermissions)
                .HasForeignKey(d => d.AppUserId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_UserFunctionPermissions_AppUsers");

            entity.HasOne(d => d.Function).WithMany(p => p.UserFunctionPermissions)
                .HasForeignKey(d => d.FunctionId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_UserFunctionPermissions_Functions");

            entity.HasOne(d => d.AssignedByUser).WithMany()
                .HasForeignKey(d => d.AssignedByUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserFunctionPermissions_AssignedByUser");
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(e => e.RefreshTokenId);

            entity.ToTable("RefreshTokens");

            entity.HasIndex(e => e.TokenHash, "UQ_RefreshTokens_TokenHash").IsUnique();
            entity.HasIndex(e => e.FamilyId, "IX_RefreshTokens_FamilyId");
            entity.HasIndex(e => new { e.AppUserId, e.RevokedAtUtc, e.ExpiresAtUtc }, "IX_RefreshTokens_AppUser_Active");

            entity.Property(e => e.TokenHash).HasMaxLength(128);
            entity.Property(e => e.ExpiresAtUtc).HasPrecision(0);
            entity.Property(e => e.CreatedAtUtc)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_RefreshTokens_CreatedAtUtc");
            entity.Property(e => e.CreatedByIp).HasMaxLength(64);
            entity.Property(e => e.UserAgent).HasMaxLength(256);
            entity.Property(e => e.RevokedAtUtc).HasPrecision(0);
            entity.Property(e => e.RevokedReason).HasMaxLength(100);
            entity.Property(e => e.ReplacedByTokenHash).HasMaxLength(128);

            entity.HasOne(d => d.AppUser).WithMany(p => p.RefreshTokens)
                .HasForeignKey(d => d.AppUserId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_RefreshTokens_AppUsers");
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.AuditLogId);

            entity.ToTable("AuditLogs");

            entity.HasIndex(e => e.CreatedAtUtc, "IX_AuditLogs_CreatedAtUtc");
            entity.HasIndex(e => new { e.EntityName, e.EntityId }, "IX_AuditLogs_EntityName_EntityId");
            entity.HasIndex(e => e.ActorUserId, "IX_AuditLogs_ActorUserId");

            entity.Property(e => e.ActorUsername).HasMaxLength(100);
            entity.Property(e => e.Action).HasMaxLength(20);
            entity.Property(e => e.EntityName).HasMaxLength(100);
            entity.Property(e => e.EntityId).HasMaxLength(128);
            entity.Property(e => e.IpAddress).HasMaxLength(64);
            entity.Property(e => e.TraceId).HasMaxLength(64);
            entity.Property(e => e.CreatedAtUtc)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_AuditLogs_CreatedAtUtc");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
