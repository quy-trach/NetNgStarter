import { HttpErrorResponse } from '@angular/common/http';
import {
  Component,
  ElementRef,
  HostListener,
  OnInit,
  ViewChild,
  inject,
} from '@angular/core';
import { finalize } from 'rxjs';
import { AuthService } from '../../../../core/auth/auth.service';
import { InjectBase } from '../../../../core/utilities/inject-base';
import { S_2_1_AccountService } from '../../../../core/services/2-security/s_2_1_account.service';
import { PermissionService } from '../../../../core/services/2-security/permission.service';
import { SecurityApiService } from '../../2-security-api.service';
import {
  PermissionActionType,
  UserAuthorizationData,
  UserFunctionPermissionItem,
  UserModulePermissionNode,
} from '../../../../core/models/2-security';

export interface ActionPermissionOption {
  code: PermissionActionType;
  labelKey: string;
  descKey: string;
  icon: string;
}

const CORE_ADMIN_ACTIONS: ReadonlySet<PermissionActionType> = new Set([
  'VIEW',
  'CREATE',
  'UPDATE',
  'DELETE',
]);

const ACTION_OPTIONS: ActionPermissionOption[] = [
  {
    code: 'VIEW',
    labelKey: 'security.permissions.options.view',
    descKey: 'security.permissions.options.viewDesc',
    icon: 'bi-eye',
  },
  {
    code: 'CREATE',
    labelKey: 'security.permissions.options.create',
    descKey: 'security.permissions.options.createDesc',
    icon: 'bi-plus-circle',
  },
  {
    code: 'UPDATE',
    labelKey: 'security.permissions.options.update',
    descKey: 'security.permissions.options.updateDesc',
    icon: 'bi-pencil-square',
  },
  {
    code: 'DELETE',
    labelKey: 'security.permissions.options.delete',
    descKey: 'security.permissions.options.deleteDesc',
    icon: 'bi-trash3',
  },
  {
    code: 'EXPORT_EXCEL',
    labelKey: 'security.permissions.options.exportExcel',
    descKey: 'security.permissions.options.exportExcelDesc',
    icon: 'bi-file-earmark-excel',
  },
  {
    code: 'EXPORT_PDF',
    labelKey: 'security.permissions.options.exportPdf',
    descKey: 'security.permissions.options.exportPdfDesc',
    icon: 'bi-file-earmark-pdf',
  },
];

@Component({
  selector: 'app-account-authorize-form',
  templateUrl: './2.1_account-authorize-form.component.html',
  styleUrl: './2.1_account-authorize-form.component.scss',
  standalone: false,
})
export class AccountAuthorizeFormComponent extends InjectBase implements OnInit {
  private readonly accountService = inject(S_2_1_AccountService);
  private readonly permissionService = inject(PermissionService);
  private readonly securityApi = inject(SecurityApiService);
  private readonly auth = inject(AuthService);

  @ViewChild('multiSelectRef') multiSelectRef?: ElementRef<HTMLElement>;

  accountId: number | null = null;

  readonly availableOptions: ActionPermissionOption[] = ACTION_OPTIONS;
  selectedActions: PermissionActionType[] = [];
  dropdownOpen = false;
  optionSearchKeyword = '';

  data: UserAuthorizationData | null = null;
  loading = false;
  loadFailed = false;
  saving = false;
  errorMessage = '';

  get currentLang(): string {
    return this.commonService.currentLanguage;
  }

  get isSelf(): boolean {
    if (!this.data) return false;
    const currentId = this.auth.currentUserId;
    if (currentId && this.data.appUserId === currentId) {
      return true;
    }
    const currentUsername = this.auth.currentUsername;
    return !!currentUsername && this.data.username.toLowerCase() === currentUsername.toLowerCase();
  }

  get filteredOptions(): ActionPermissionOption[] {
    const kw = this.optionSearchKeyword.trim().toLowerCase();
    if (!kw) return this.availableOptions;
    return this.availableOptions.filter((opt) => {
      const translatedLabel = this.translate.instant(opt.labelKey).toLowerCase();
      const translatedDesc = this.translate.instant(opt.descKey).toLowerCase();
      return (
        opt.code.toLowerCase().includes(kw) ||
        translatedLabel.includes(kw) ||
        translatedDesc.includes(kw)
      );
    });
  }

  get isAllSelected(): boolean {
    return this.availableOptions.every((opt) => this.selectedActions.includes(opt.code));
  }

  get isAllFunctionsSelected(): boolean {
    const total = this.getTotalFeatureCount();
    return total > 0 && this.getTotalSelectedCount() === total;
  }

  ngOnInit(): void {
    this.route.paramMap.subscribe((params) => {
      const idParam = Number(params.get('accountId'));
      if (!idParam || Number.isNaN(idParam) || idParam <= 0) {
        this.cancel();
        return;
      }
      this.accountId = idParam;
      this.loadAuthorizations();
    });
  }

  get isAdminProtected(): boolean {
    return this.isSelf || Boolean(this.data?.isSystemAdmin);
  }

  isSecurityLocked(module: UserModulePermissionNode): boolean {
    return this.isAdminProtected && module.functionCode === 'SECURITY';
  }

  isActionLocked(code: PermissionActionType): boolean {
    return this.isAdminProtected && CORE_ADMIN_ACTIONS.has(code);
  }

  get securityLockTooltipKey(): string {
    return this.isSelf
      ? 'security.accounts.selfSecurityLocked'
      : 'security.accounts.adminSecurityLocked';
  }

  get actionsLockTooltipKey(): string {
    return this.isSelf
      ? 'security.accounts.selfActionsLocked'
      : 'security.accounts.adminActionsLocked';
  }

  get canClearActions(): boolean {
    return this.selectedActions.some((code) => !this.isActionLocked(code));
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    if (!this.dropdownOpen) return;
    const target = event.target as HTMLElement;
    if (this.multiSelectRef && !this.multiSelectRef.nativeElement.contains(target)) {
      this.dropdownOpen = false;
    }
  }

  loadAuthorizations(): void {
    if (!this.accountId) return;

    this.loading = true;
    this.loadFailed = false;
    this.errorMessage = '';
    this.data = null;
    this.selectedActions = [];

    this.accountService
      .getUserAuthorizations(this.accountId)
      .pipe(finalize(() => (this.loading = false)))
      .subscribe({
        next: (res) => {
          this.data = res;
          if (Array.isArray(res.actions)) {
            this.selectedActions = res.actions.map((a) => a.toUpperCase() as PermissionActionType);
          } else {
            this.selectedActions = ['VIEW', 'CREATE', 'UPDATE', 'DELETE', 'EXPORT_EXCEL', 'EXPORT_PDF'];
          }
          for (const mod of this.data.modules) {
            this.updateModuleState(mod);
          }
        },
        error: () => {
          this.loadFailed = true;
          this.errorMessage = 'security.accounts.messages.loadAuthorizationsFailed';
        },
      });
  }

  // --- Multi-select action permission methods ---
  openDropdown(): void {
    this.dropdownOpen = true;
  }

  toggleDropdown(event?: MouseEvent): void {
    event?.stopPropagation();
    this.dropdownOpen = !this.dropdownOpen;
  }

  closeDropdown(): void {
    this.dropdownOpen = false;
  }

  isSelected(code: PermissionActionType): boolean {
    return this.selectedActions.includes(code);
  }

  getOptionByCode(code: PermissionActionType): ActionPermissionOption | undefined {
    return this.availableOptions.find((o) => o.code === code);
  }

  toggleOption(code: PermissionActionType, event: Event): void {
    event.stopPropagation();
    if (this.isSelected(code)) {
      if (this.isActionLocked(code)) {
        return;
      }
      this.selectedActions = this.selectedActions.filter((c) => c !== code);
    } else {
      this.selectedActions = [...this.selectedActions, code];
    }
  }

  removeAction(code: PermissionActionType, event: Event): void {
    event.stopPropagation();
    if (this.isActionLocked(code)) {
      return;
    }
    this.selectedActions = this.selectedActions.filter((c) => c !== code);
  }

  selectAll(event?: Event): void {
    event?.stopPropagation();
    this.selectedActions = this.availableOptions.map((opt) => opt.code);
  }

  clearAll(event?: Event): void {
    event?.stopPropagation();
    if (this.isAdminProtected) {
      this.selectedActions = this.selectedActions.filter((code) => CORE_ADMIN_ACTIONS.has(code));
      return;
    }
    this.selectedActions = [];
  }

  trackByOptionCode(_index: number, item: ActionPermissionOption): string {
    return item.code;
  }

  // --- Function tree methods ---
  selectAllFunctions(): void {
    if (!this.data) return;
    for (const mod of this.data.modules) {
      mod.canView = true;
      mod.isAllSelected = true;
      mod.isIndeterminate = false;
      for (const feat of mod.features) {
        feat.canView = true;
      }
    }
  }

  clearAllFunctions(): void {
    if (!this.data) return;
    for (const mod of this.data.modules) {
      if (this.isSecurityLocked(mod)) {
        continue;
      }
      mod.canView = false;
      mod.isAllSelected = false;
      mod.isIndeterminate = false;
      for (const feat of mod.features) {
        feat.canView = false;
      }
    }
  }

  updateModuleState(module: UserModulePermissionNode): void {
    if (module.features.length === 0) {
      module.isAllSelected = module.canView;
      module.isIndeterminate = false;
      return;
    }
    const selected = module.features.filter((f) => f.canView).length;
    const total = module.features.length;

    if (total > 0 && selected === total) {
      module.isAllSelected = true;
      module.isIndeterminate = false;
      module.canView = true;
    } else if (module.canView || selected > 0) {
      module.canView = true;
      module.isAllSelected = false;
      module.isIndeterminate = true;
    } else {
      module.isAllSelected = false;
      module.isIndeterminate = false;
    }
  }

  toggleModule(module: UserModulePermissionNode): void {
    if (this.isSecurityLocked(module)) {
      return;
    }

    if (module.features.length === 0) {
      module.canView = !module.canView;
      module.isAllSelected = module.canView;
      module.isIndeterminate = false;
      return;
    }

    if (module.isAllSelected) {
      module.canView = false;
      module.isAllSelected = false;
      module.isIndeterminate = false;
      for (const feat of module.features) {
        feat.canView = false;
      }
    } else {
      module.canView = true;
      module.isAllSelected = true;
      module.isIndeterminate = false;
      for (const feat of module.features) {
        feat.canView = true;
      }
    }
  }

  onFeatureChange(module: UserModulePermissionNode, feature?: UserFunctionPermissionItem): void {
    if (this.isSecurityLocked(module) && feature) {
      feature.canView = true;
    }
    this.updateModuleState(module);
  }

  getSelectedFeatureCount(module: UserModulePermissionNode): number {
    if (module.features.length === 0) {
      return module.canView || module.isAllSelected ? 1 : 0;
    }
    return module.features.filter((f) => f.canView).length;
  }

  getTotalSelectedCount(): number {
    if (!this.data) return 0;
    return this.data.modules.reduce((sum, m) => sum + this.getSelectedFeatureCount(m), 0);
  }

  getTotalFeatureCount(): number {
    if (!this.data) return 0;
    return this.data.modules.reduce(
      (sum, m) => sum + (m.features.length === 0 ? 1 : m.features.length),
      0,
    );
  }

  getModuleIconClass(icon: string | null | undefined): string {
    if (!icon) {
      return 'bi bi-folder2-open';
    }
    const cleanIcon = icon.trim();
    if (cleanIcon.startsWith('bi-')) {
      return `bi ${cleanIcon}`;
    }
    return `bi bi-${cleanIcon}`;
  }

  save(): void {
    if (!this.data || !this.accountId || this.saving) return;

    if (this.isAdminProtected) {
      for (const requiredAction of CORE_ADMIN_ACTIONS) {
        if (!this.selectedActions.includes(requiredAction)) {
          this.selectedActions = [...this.selectedActions, requiredAction];
        }
      }

      const securityMod = this.data.modules.find((m) => m.functionCode === 'SECURITY');
      if (securityMod) {
        securityMod.canView = true;
        securityMod.isAllSelected = true;
        securityMod.isIndeterminate = false;
        for (const feat of securityMod.features) {
          feat.canView = true;
        }
      }
    }

    const functionIds: number[] = [];
    for (const mod of this.data.modules) {
      if (mod.canView || mod.isAllSelected || mod.features.some((f) => f.canView)) {
        functionIds.push(mod.functionId);
      }
      for (const feat of mod.features) {
        if (feat.canView) {
          functionIds.push(feat.functionId);
        }
      }
    }

    this.errorMessage = '';
    this.saving = true;
    this.accountService
      .saveUserAuthorizations(this.accountId, {
        functionIds,
        actions: this.selectedActions,
      })
      .pipe(finalize(() => (this.saving = false)))
      .subscribe({
        next: () => {
          this.toast.success('security.accounts.messages.authorizationsSaved');
          this.securityApi.refreshNavigation();
          this.permissionService.loadMyPermissions().subscribe({
            error: () => {},
          });
          this.cancel();
        },
        error: (err: HttpErrorResponse) => {
          const backendKey = err.error?.message;
          if (typeof backendKey === 'string' && backendKey.startsWith('security.')) {
            this.errorMessage = backendKey;
            this.toast.error(backendKey);
            return;
          }
          this.errorMessage = this.toast.handleHttpError(
            err,
            {},
            'security.accounts.messages.authorizationsSaveFailed'
          );
        },
      });
  }

  cancel(): void {
    this.dropdownOpen = false;
    void this.router.navigateByUrl('/security/accounts');
  }

  trackByFunctionId(_index: number, item: { functionId: number }): number {
    return item.functionId;
  }
}
