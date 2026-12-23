import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import {
  AccountDetail,
  AccountRole,
  AccountSummary,
  AuditLogItem,
  AuditLogQueryRequest,
  CreateAccountRequest,
  FunctionCatalogItem,
  FunctionWriteRequest,
  UpdateAccountRequest,
  UserEffectivePermissions,
} from '../../core/models/2-security';
import { S_2_1_AccountService } from '../../core/services/2-security/s_2_1_account.service';
import { S_2_2_FunctionService } from '../../core/services/2-security/s_2_2_function.service';
import { S_2_3_AuditLogService } from '../../core/services/2-security/s_2_3_audit-log.service';
import { PermissionService } from '../../core/services/2-security/permission.service';
import { PagedResult } from '../../core/models/common/pagination.models';

export * from '../../core/models/2-security';

/**
 * Facade service for Security module.
 * Delegates account requests to S_2_1_AccountService, function requests to S_2_2_FunctionService,
 * and user permissions to PermissionService.
 */
@Injectable({ providedIn: 'root' })
export class SecurityApiService {
  readonly navigationRefresh$: Observable<void>;

  constructor(
    private readonly accountService: S_2_1_AccountService,
    private readonly functionService: S_2_2_FunctionService,
    private readonly auditLogService: S_2_3_AuditLogService,
    private readonly permissionService: PermissionService,
  ) {
    this.navigationRefresh$ = this.functionService.navigationRefresh$;
  }

  getAccounts(): Observable<AccountSummary[]> {
    return this.accountService.getAccounts();
  }

  getAccountById(appUserId: number): Observable<AccountDetail> {
    return this.accountService.getAccountById(appUserId);
  }

  getAssignableRoles(): Observable<AccountRole[]> {
    return this.accountService.getAssignableRoles();
  }

  createAccount(request: CreateAccountRequest): Observable<AccountSummary> {
    return this.accountService.createAccount(request);
  }

  updateAccount(appUserId: number, request: UpdateAccountRequest): Observable<AccountSummary> {
    return this.accountService.updateAccount(appUserId, request);
  }

  getFunctions(): Observable<FunctionCatalogItem[]> {
    return this.functionService.getFunctions();
  }

  getNavigation(): Observable<FunctionCatalogItem[]> {
    return this.functionService.getNavigation();
  }

  createFunction(request: FunctionWriteRequest): Observable<FunctionCatalogItem> {
    return this.functionService.createFunction(request);
  }

  updateFunction(functionId: number, request: FunctionWriteRequest): Observable<FunctionCatalogItem> {
    return this.functionService.updateFunction(functionId, request);
  }

  deactivateFunction(functionId: number): Observable<void> {
    return this.functionService.deactivateFunction(functionId);
  }

  refreshNavigation(): void {
    this.functionService.refreshNavigation();
  }

  getMyPermissions(): Observable<UserEffectivePermissions> {
    return this.permissionService.loadMyPermissions();
  }

  getAuditLogs(request: AuditLogQueryRequest): Observable<PagedResult<AuditLogItem>> {
    return this.auditLogService.getAuditLogs(request);
  }

  getAuditLogEntities(): Observable<string[]> {
    return this.auditLogService.getEntityNames();
  }
}
