export type PermissionActionType =
  | 'VIEW'
  | 'CREATE'
  | 'UPDATE'
  | 'DELETE'
  | 'EXPORT'
  | 'EXPORT_EXCEL'
  | 'EXPORT_PDF';

export interface ActionPermissionFlags {
  canView: boolean;
  canCreate: boolean;
  canUpdate: boolean;
  canDelete: boolean;
  canExport: boolean;
  canExportPdf: boolean;
}

export interface UserEffectivePermissions {
  appUserId: number;
  isSystemAdmin: boolean;
  actions: PermissionActionType[];
  permissions: Record<string, ActionPermissionFlags>;
}
