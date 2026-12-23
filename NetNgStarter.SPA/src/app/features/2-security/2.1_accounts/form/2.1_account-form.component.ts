import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject } from '@angular/core';
import { finalize } from 'rxjs';
import { InjectBase } from '../../../../core/utilities/inject-base';
import { S_2_1_AccountService } from '../../../../core/services/2-security/s_2_1_account.service';
import { AccountRole, CreateAccountRequest } from '../../../../core/models/2-security';

@Component({
  selector: 'app-account-form',
  templateUrl: './2.1_account-form.component.html',
  styleUrl: './2.1_account-form.component.scss',
  standalone: false,
})
export class AccountFormComponent extends InjectBase implements OnInit {
  private readonly accountService = inject(S_2_1_AccountService);

  roles: AccountRole[] = [];
  loadingRoles = false;
  rolesLoadFailed = false;
  saving = false;
  errorMessage = '';
  passwordConfirmation = '';
  form: CreateAccountRequest = this.emptyForm();

  // UX Enhancements
  showPassword = false;
  showConfirmPassword = false;
  submitted = false;

  ngOnInit(): void {
    this.loadRoles();
  }

  loadRoles(): void {
    this.loadingRoles = true;
    this.errorMessage = '';
    this.rolesLoadFailed = false;
    this.accountService
      .getAssignableRoles()
      .pipe(finalize(() => (this.loadingRoles = false)))
      .subscribe({
        next: (roles) => {
          this.roles = roles;
        },
        error: (error: HttpErrorResponse) => {
          this.errorMessage = this.toast.handleHttpError(error, {}, 'common.errors.loadFailed', false);
          this.rolesLoadFailed = true;
        },
      });
  }

  toggleRole(roleId: number, event: Event): void {
    if (!(event.target instanceof HTMLInputElement)) {
      return;
    }

    const checked = event.target.checked;
    this.form.roleIds = checked
      ? [...this.form.roleIds, roleId]
      : this.form.roleIds.filter((selectedRoleId) => selectedRoleId !== roleId);
  }

  saveAccount(): void {
    this.submitted = true;

    if (this.saving || this.loadingRoles) {
      return;
    }

    if (!this.form.username.trim() || !this.form.displayName.trim() || !this.form.password) {
      return;
    }

    if (this.form.password.length < 12) {
      this.errorMessage = 'security.accounts.passwordPolicy';
      return;
    }

    if (this.form.password !== this.passwordConfirmation) {
      this.errorMessage = 'security.accounts.messages.passwordMismatch';
      return;
    }

    if (this.form.roleIds.length === 0) {
      this.errorMessage = 'security.accounts.messages.roleRequired';
      return;
    }

    this.errorMessage = '';
    this.saving = true;
    const request: CreateAccountRequest = {
      ...this.form,
      username: this.form.username.trim(),
      displayName: this.form.displayName.trim(),
      roleIds: [...this.form.roleIds],
    };

    this.accountService
      .createAccount(request)
      .pipe(finalize(() => (this.saving = false)))
      .subscribe({
        next: () => {
          this.toast.success('common.messages.createSuccess');
          void this.router.navigateByUrl('/security/accounts');
        },
        error: (error: HttpErrorResponse) => {
          this.errorMessage = this.toast.handleHttpError(error, {
            409: 'security.accounts.messages.usernameConflict',
            400: 'security.accounts.messages.invalidAccount',
          });
        },
      });
  }

  cancel(): void {
    void this.router.navigateByUrl('/security/accounts');
  }

  trackByRoleId(_index: number, role: AccountRole): number {
    return role.roleId;
  }

  private emptyForm(): CreateAccountRequest {
    return {
      username: '',
      displayName: '',
      password: '',
      roleIds: [],
    };
  }
}
