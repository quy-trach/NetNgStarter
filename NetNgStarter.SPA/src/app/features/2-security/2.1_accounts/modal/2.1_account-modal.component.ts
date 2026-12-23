import { HttpErrorResponse } from '@angular/common/http';
import { Component, EventEmitter, Input, OnChanges, Output, SimpleChanges, inject } from '@angular/core';
import { finalize, forkJoin } from 'rxjs';
import { InjectBase } from '../../../../core/utilities/inject-base';
import { S_2_1_AccountService } from '../../../../core/services/2-security/s_2_1_account.service';
import { AuthService } from '../../../../core/auth/auth.service';
import {
  AccountDetail,
  AccountRole,
  UpdateAccountRequest,
} from '../../../../core/models/2-security';

@Component({
  selector: 'app-account-modal',
  templateUrl: './2.1_account-modal.component.html',
  styleUrl: './2.1_account-modal.component.scss',
  standalone: false,
})
export class AccountModalComponent extends InjectBase implements OnChanges {
  private readonly accountService = inject(S_2_1_AccountService);
  private readonly auth = inject(AuthService);

  @Input() isOpen = false;
  @Input() accountId: number | null = null;
  @Input() mode: 'view' | 'edit' = 'view';

  @Output() close = new EventEmitter<void>();
  @Output() saved = new EventEmitter<void>();
  @Output() modeChange = new EventEmitter<'view' | 'edit'>();

  account: AccountDetail | null = null;
  roles: AccountRole[] = [];

  loading = false;
  saving = false;
  submitted = false;
  errorMessage = '';

  // Form State
  form = {
    username: '',
    displayName: '',
    isActive: true,
    roleIds: [] as number[],
    changePassword: false,
    newPassword: '',
    confirmPassword: '',
  };

  showNewPassword = false;
  showConfirmPassword = false;

  get isSelf(): boolean {
    if (!this.account) return false;
    const currentId = this.auth.currentUserId;
    if (currentId && this.account.appUserId === currentId) {
      return true;
    }
    const currentUsername = this.auth.currentUsername;
    return !!currentUsername && this.account.username.toLowerCase() === currentUsername.toLowerCase();
  }

  isRoleLocked(role: AccountRole): boolean {
    if (this.mode === 'view') return true;
    if (this.isSelf) {
      return true;
    }
    return false;
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (this.isOpen && (changes['isOpen'] || changes['accountId'])) {
      this.loadData();
    }
  }

  loadData(): void {
    if (!this.accountId) return;

    this.loading = true;
    this.errorMessage = '';
    this.submitted = false;
    this.resetPasswordFields();

    forkJoin({
      account: this.accountService.getAccountById(this.accountId),
      roles: this.accountService.getAssignableRoles(),
    })
      .pipe(finalize(() => (this.loading = false)))
      .subscribe({
        next: ({ account, roles }) => {
          this.account = account;
          this.roles = roles;
          this.form = {
            username: account.username,
            displayName: account.displayName,
            isActive: account.isActive,
            roleIds: [...account.roleIds],
            changePassword: false,
            newPassword: '',
            confirmPassword: '',
          };
        },
        error: (err: HttpErrorResponse) => {
          this.errorMessage = this.toast.handleHttpError(err, {}, 'common.errors.loadFailed', false);
        },
      });
  }

  switchToEdit(): void {
    this.mode = 'edit';
    this.modeChange.emit('edit');
  }

  toggleRole(roleId: number, event: Event): void {
    if (this.mode === 'view' || this.isSelf) {
      (event.target as HTMLInputElement).checked = this.form.roleIds.includes(roleId);
      return;
    }
    const isChecked = (event.target as HTMLInputElement).checked;
    if (isChecked) {
      if (!this.form.roleIds.includes(roleId)) {
        this.form.roleIds.push(roleId);
      }
    } else {
      this.form.roleIds = this.form.roleIds.filter((id) => id !== roleId);
    }
  }

  toggleNewPassword(): void {
    this.showNewPassword = !this.showNewPassword;
  }

  toggleConfirmPassword(): void {
    this.showConfirmPassword = !this.showConfirmPassword;
  }

  private resetPasswordFields(): void {
    this.form.changePassword = false;
    this.form.newPassword = '';
    this.form.confirmPassword = '';
    this.showNewPassword = false;
    this.showConfirmPassword = false;
  }

  save(): void {
    if (this.mode === 'view' || !this.accountId) return;

    this.submitted = true;
    this.errorMessage = '';

    // Validation
    if (this.isSelf && !this.form.isActive) {
      this.errorMessage = 'security.accounts.messages.cannotDeactivateSelf';
      return;
    }
    if (this.isSelf) {
      const originalRoleIds = new Set(this.account?.roleIds || []);
      const newRoleIds = new Set(this.form.roleIds);
      const isUnchanged = originalRoleIds.size === newRoleIds.size && [...originalRoleIds].every((id) => newRoleIds.has(id));
      if (!isUnchanged) {
        this.errorMessage = 'security.accounts.messages.cannotChangeRolesSelf';
        return;
      }
    }
    if (!this.form.displayName.trim() || this.form.roleIds.length === 0) {
      return;
    }

    if (this.form.changePassword) {
      if (!this.form.newPassword || this.form.newPassword.length < 12) {
        return;
      }
      if (this.form.newPassword !== this.form.confirmPassword) {
        return;
      }
    }

    this.saving = true;
    const request: UpdateAccountRequest = {
      displayName: this.form.displayName.trim(),
      isActive: this.form.isActive,
      roleIds: this.form.roleIds,
      newPassword: this.form.changePassword ? this.form.newPassword : null,
    };

    this.accountService
      .updateAccount(this.accountId, request)
      .pipe(finalize(() => (this.saving = false)))
      .subscribe({
        next: () => {
          this.toast.success('common.messages.updateSuccess');
          if (this.isSelf && request.displayName) {
            this.auth.updateDisplayName(request.displayName);
          }
          this.saved.emit();
          this.onClose();
        },
        error: (err: HttpErrorResponse) => {
          this.errorMessage = this.toast.handleHttpError(
            err,
            {
              400: (err.error?.message && (err.error.message.startsWith('security.') || err.error.message.startsWith('common.')))
                ? err.error.message
                : 'security.accounts.messages.invalidAccount',
              409: 'common.errors.conflict',
            },
            'common.errors.saveFailed',
            false,
          );
        },
      });
  }

  onClose(): void {
    this.submitted = false;
    this.errorMessage = '';
    this.close.emit();
  }

  trackByRoleId(_index: number, role: AccountRole): number {
    return role.roleId;
  }
}
