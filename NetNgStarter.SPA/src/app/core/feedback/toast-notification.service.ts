import { Injectable } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { Subject } from 'rxjs';
import { ToastNotification, ToastType } from '../models/feedback';

export type { ToastType, ToastNotification };

@Injectable({ providedIn: 'root' })
export class ToastNotificationService {
  private readonly notifications = new Subject<ToastNotification>();
  private readonly clearSubject = new Subject<void>();
  private nextId = 0;
  readonly notifications$ = this.notifications.asObservable();
  readonly clear$ = this.clearSubject.asObservable();

  constructor(private readonly translate: TranslateService) {}

  success(messageKey: string, titleKey = 'feedback.success'): void {
    this.show('success', messageKey, titleKey);
  }

  error(messageKey: string, titleKey = 'feedback.error'): void {
    this.show('error', messageKey, titleKey);
  }

  warning(messageKey: string, titleKey = 'feedback.warning'): void {
    this.show('warning', messageKey, titleKey);
  }

  info(messageKey: string, titleKey = 'feedback.info'): void {
    this.show('info', messageKey, titleKey);
  }

  clearAll(): void {
    this.clearSubject.next();
  }

  /**
   * Standard enterprise HTTP error handler.
   * Maps HTTP status codes to shared system error translation keys (common.errors.*),
   * while allowing custom overrides per status code.
   *
   * @param error The HttpErrorResponse or unknown error.
   * @param overrides Map of HTTP status codes to feature-specific translation keys (e.g. { 409: 'security.accounts.messages.usernameConflict' }) or a fallback key string.
   * @param defaultKey Fallback translation key if status is not mapped. Defaults to 'common.errors.saveFailed'.
   * @param showToast Whether to immediately trigger a toast error notification. Defaults to true.
   * @returns The resolved translation key so the component can assign it to an inline error banner if needed.
   */
  handleHttpError(
    error: unknown,
    overrides?: Partial<Record<number, string>> | string,
    defaultKey = 'common.errors.saveFailed',
    showToast = true,
  ): string {
    const status =
      error && typeof error === 'object' && 'status' in error
        ? Number((error as { status: unknown }).status)
        : 0;

    // 401 Unauthorized is handled centrally by authInterceptor (session expiration redirect)
    if (status === 401) {
      return 'common.errors.unauthorized';
    }

    let resolvedOverrides: Partial<Record<number, string>> | undefined;
    let resolvedDefaultKey = defaultKey;
    if (typeof overrides === 'string') {
      resolvedDefaultKey = overrides;
      resolvedOverrides = undefined;
    } else {
      resolvedOverrides = overrides;
    }

    let key: string;
    if (resolvedOverrides && resolvedOverrides[status]) {
      key = resolvedOverrides[status]!;
    } else {
      switch (status) {
        case 400:
          key = 'common.errors.badRequest';
          break;
        case 403:
          key = 'common.errors.forbidden';
          break;
        case 404:
          key = 'common.errors.notFound';
          break;
        case 409:
          key = 'common.errors.conflict';
          break;
        case 500:
        case 0:
          key = 'common.errors.serverError';
          break;
        default:
          key = resolvedDefaultKey;
          break;
      }
    }

    if (showToast) {
      this.error(key);
    }

    return key;
  }

  private show(type: ToastType, messageKey: string, titleKey: string): void {
    this.notifications.next({
      id: ++this.nextId,
      type,
      title: this.translate.instant(titleKey),
      message: this.translate.instant(messageKey),
    });
  }
}
