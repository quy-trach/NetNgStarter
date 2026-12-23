import { HttpClient } from '@angular/common/http';
import { Injectable, signal } from '@angular/core';
import { Observable, tap, catchError } from 'rxjs';
import { apiBaseUrl } from '../../api-config';
import {
  ActionPermissionFlags,
  PermissionActionType,
  UserEffectivePermissions,
} from '../../models/2-security';
import { IClearCache } from '../cache.service';

const KNOWN_ACTIONS = new Set<string>([
  'VIEW',
  'CREATE',
  'UPDATE',
  'DELETE',
  'EXPORT',
  'EXPORT_EXCEL',
  'EXPORT_PDF',
]);

@Injectable({
  providedIn: 'root',
})
export class PermissionService implements IClearCache {
  private readonly apiUrl = `${apiBaseUrl}/2.1/accounts`;

  // Reactive state for the current logged-in user
  readonly effectivePermissions = signal<Record<string, ActionPermissionFlags>>({});
  readonly effectiveActions = signal<string[]>([]);
  readonly isSystemAdmin = signal<boolean>(false);
  readonly permissionsLoaded = signal<boolean>(false);

  constructor(private readonly http: HttpClient) {}

  clearParams(): void {
    this.effectivePermissions.set({});
    this.effectiveActions.set([]);
    this.isSystemAdmin.set(false);
    this.permissionsLoaded.set(false);
  }

  /**
   * Load effective permissions for the current authenticated user.
   */
  loadMyPermissions(): Observable<UserEffectivePermissions> {
    return this.http.get<UserEffectivePermissions>(`${this.apiUrl}/my-permissions`).pipe(
      tap((res) => {
        this.isSystemAdmin.set(res.isSystemAdmin);
        this.effectiveActions.set((res.actions ?? []).map((a) => a.toUpperCase()));
        this.effectivePermissions.set(res.permissions ?? {});
        this.permissionsLoaded.set(true);
      }),
      catchError((err) => {
        this.permissionsLoaded.set(true);
        throw err;
      }),
    );
  }

  /**
   * Shared permission check function ("checkFunctions").
   * Supports both:
   *   - checkFunctions('CREATE') / checkFunctions('EXPORT_EXCEL') / checkFunctions('EXPORT_PDF')
   *   - checkFunctions('TENANT_MANAGE', 'CREATE')
   */
  checkFunctions(functionOrAction: string, action?: PermissionActionType): boolean {
    if (!this.permissionsLoaded()) {
      return true;
    }

    if (this.isSystemAdmin() && Object.keys(this.effectivePermissions()).length === 0) {
      return true;
    }

    if (!action) {
      const upper = functionOrAction.toUpperCase();
      if (KNOWN_ACTIONS.has(upper)) {
        return this.checkGlobalAction(upper as PermissionActionType);
      }
      const flags = this.effectivePermissions()[functionOrAction];
      return flags?.canView ?? false;
    }

    const flags = this.effectivePermissions()[functionOrAction];
    if (!flags) {
      return false;
    }

    switch (action) {
      case 'VIEW':
        return flags.canView;
      case 'CREATE':
        return flags.canCreate;
      case 'UPDATE':
        return flags.canUpdate;
      case 'DELETE':
        return flags.canDelete;
      case 'EXPORT':
        return flags.canExport || (flags.canExportPdf ?? false);
      case 'EXPORT_EXCEL':
        return flags.canExport;
      case 'EXPORT_PDF':
        return flags.canExportPdf ?? flags.canExport;
      default:
        return false;
    }
  }

  private checkGlobalAction(action: PermissionActionType): boolean {
    const actions = this.effectiveActions();
    if (action === 'EXPORT') {
      return actions.includes('EXPORT_EXCEL') || actions.includes('EXPORT_PDF');
    }
    return actions.includes(action);
  }

  hasPermission(functionOrAction: string, action?: PermissionActionType): boolean {
    return this.checkFunctions(functionOrAction, action);
  }
}
