namespace NetNgStarter.Application.Security.Accounts.DTOs;

public sealed record UserEffectivePermissionsDto(
    long AppUserId,
    bool IsSystemAdmin,
    IReadOnlyList<string> Actions,
    IReadOnlyDictionary<string, ActionPermissionFlagsDto> Permissions);

public sealed record ActionPermissionFlagsDto(
    bool CanView,
    bool CanCreate,
    bool CanUpdate,
    bool CanDelete,
    bool CanExport,
    bool CanExportPdf);
