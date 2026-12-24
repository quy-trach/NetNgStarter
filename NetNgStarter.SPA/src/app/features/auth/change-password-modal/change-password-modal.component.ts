import { HttpErrorResponse } from '@angular/common/http';
import {
  Component,
  EventEmitter,
  Input,
  OnChanges,
  Output,
  SimpleChanges,
  inject,
} from '@angular/core';
import { finalize } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { ToastNotificationService } from '../../../core/feedback/toast-notification.service';

@Component({
  selector: 'app-change-password-modal',
  templateUrl: './change-password-modal.component.html',
  styleUrl: './change-password-modal.component.scss',
  standalone: false,
})
export class ChangePasswordModalComponent implements OnChanges {
  private readonly authService = inject(AuthService);
  private readonly toast = inject(ToastNotificationService);

  @Input() isOpen = false;
  @Output() close = new EventEmitter<void>();

  submitting = false;
  submitted = false;
  errorKey = '';

  showCurrent = false;
  showNew = false;
  showConfirm = false;

  form = {
    currentPassword: '',
    newPassword: '',
    confirmPassword: '',
  };

  get isLengthValid(): boolean {
    return this.form.newPassword.length >= 12;
  }

  get isSameAsCurrent(): boolean {
    return (
      !!this.form.currentPassword &&
      !!this.form.newPassword &&
      this.form.currentPassword === this.form.newPassword
    );
  }

  get isMismatch(): boolean {
    return (
      !!this.form.confirmPassword &&
      this.form.newPassword !== this.form.confirmPassword
    );
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['isOpen'] && this.isOpen) {
      this.resetForm();
    }
  }

  onClose(): void {
    if (this.submitting) {
      return;
    }
    this.close.emit();
  }

  submit(): void {
    this.submitted = true;
    this.errorKey = '';

    if (
      !this.form.currentPassword ||
      !this.isLengthValid ||
      this.isSameAsCurrent ||
      this.isMismatch ||
      !this.form.confirmPassword
    ) {
      return;
    }

    this.submitting = true;
    this.authService
      .changePassword({
        currentPassword: this.form.currentPassword,
        newPassword: this.form.newPassword,
        confirmPassword: this.form.confirmPassword,
      })
      .pipe(finalize(() => (this.submitting = false)))
      .subscribe({
        next: () => {
          this.toast.success('auth.changePassword.messages.success');
          this.close.emit();
        },
        error: (error: HttpErrorResponse) => {
          if (error.status === 429) {
            this.errorKey = 'auth.changePassword.messages.tooManyAttempts';
            this.toast.error(this.errorKey);
            return;
          }

          const serverKey =
            typeof error.error?.message === 'string' && error.error.message
              ? error.error.message
              : undefined;

          this.errorKey = this.toast.handleHttpError(
            error,
            serverKey ? { 400: serverKey } : undefined,
            'common.errors.saveFailed',
          );
        },
      });
  }

  private resetForm(): void {
    this.submitting = false;
    this.submitted = false;
    this.errorKey = '';
    this.showCurrent = false;
    this.showNew = false;
    this.showConfirm = false;
    this.form = {
      currentPassword: '',
      newPassword: '',
      confirmPassword: '',
    };
  }
}
