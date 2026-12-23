using NetNgStarter.Application.Security.Accounts.Services;

namespace NetNgStarter.Application.Security.Permissions;

public sealed record CheckUserPermissionQuery(
    long AppUserId,
    string FunctionCode,
    PermissionAction Action) : IRequest<bool>;

public sealed class CheckUserPermissionHandler(IAccountManagementStore store)
    : IRequestHandler<CheckUserPermissionQuery, bool>
{
    public async Task<bool> Handle(
        CheckUserPermissionQuery request,
        CancellationToken cancellationToken)
    {
        var effective = await store.GetUserEffectivePermissionsAsync(request.AppUserId, cancellationToken);

        if (!string.IsNullOrWhiteSpace(request.FunctionCode) &&
            effective.Permissions.TryGetValue(request.FunctionCode, out var flags))
        {
            return request.Action switch
            {
                PermissionAction.View => flags.CanView,
                PermissionAction.Create => flags.CanCreate,
                PermissionAction.Update => flags.CanUpdate,
                PermissionAction.Delete => flags.CanDelete,
                PermissionAction.Export => flags.CanExport || flags.CanExportPdf,
                PermissionAction.ExportExcel => flags.CanExport,
                PermissionAction.ExportPdf => flags.CanExportPdf,
                _ => false
            };
        }

        if (effective.IsSystemAdmin && effective.Permissions.Count == 0)
        {
            return true;
        }

        var actionSet = effective.Actions.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return request.Action switch
        {
            PermissionAction.View => actionSet.Contains("VIEW"),
            PermissionAction.Create => actionSet.Contains("CREATE"),
            PermissionAction.Update => actionSet.Contains("UPDATE"),
            PermissionAction.Delete => actionSet.Contains("DELETE"),
            PermissionAction.Export => actionSet.Contains("EXPORT_EXCEL") || actionSet.Contains("EXPORT_PDF"),
            PermissionAction.ExportExcel => actionSet.Contains("EXPORT_EXCEL"),
            PermissionAction.ExportPdf => actionSet.Contains("EXPORT_PDF"),
            _ => false
        };
    }
}
