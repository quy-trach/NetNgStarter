import { Injectable } from '@angular/core';
import { Observable, ReplaySubject, Subject } from 'rxjs';
import { ConfirmationDialog, ConfirmationOptions, ConfirmationTone } from '../models/feedback';

export type { ConfirmationTone, ConfirmationDialog, ConfirmationOptions };

@Injectable({ providedIn: 'root' })
export class ConfirmationDialogService {
  private readonly dialogSubject = new Subject<ConfirmationDialog | null>();
  private activeResult: ReplaySubject<boolean> | null = null;
  readonly dialog$ = this.dialogSubject.asObservable();

  /**
   * Generic confirmation dialog with custom options.
   */
  confirm(
    messageKey: string,
    messageParams?: Record<string, string | number>,
    options: ConfirmationOptions = {},
  ): Observable<boolean> {
    if (this.activeResult) {
      throw new Error('A confirmation dialog is already open.');
    }

    const result = new ReplaySubject<boolean>(1);
    this.activeResult = result;
    this.dialogSubject.next({
      titleKey: options.titleKey ?? 'feedback.confirmTitle',
      messageKey,
      messageParams,
      confirmLabelKey: options.confirmLabelKey ?? 'common.confirm',
      cancelLabelKey: options.cancelLabelKey ?? 'common.cancel',
      tone: options.tone ?? 'primary',
    });

    return new Observable<boolean>((subscriber) => {
      const subscription = result.subscribe(subscriber);
      return () => {
        subscription.unsubscribe();
        if (this.activeResult === result) {
          this.resolve(false);
        }
      };
    });
  }

  /**
   * High-risk / Destructive confirmation (Delete, Deactivate, Revoke).
   * Displays red danger styling and auto-focuses Cancel button for safety.
   */
  confirmDanger(
    messageKey: string,
    messageParams?: Record<string, string | number>,
    options: Omit<ConfirmationOptions, 'tone'> = {},
  ): Observable<boolean> {
    return this.confirm(messageKey, messageParams, {
      ...options,
      tone: 'danger',
      titleKey: options.titleKey ?? 'feedback.warning',
      confirmLabelKey: options.confirmLabelKey ?? 'common.confirm',
    });
  }

  /**
   * Business warning confirmation (Risk of data alteration, unsaved changes, early termination).
   * Displays amber warning styling and auto-focuses Cancel button for safety.
   */
  confirmWarning(
    messageKey: string,
    messageParams?: Record<string, string | number>,
    options: Omit<ConfirmationOptions, 'tone'> = {},
  ): Observable<boolean> {
    return this.confirm(messageKey, messageParams, {
      ...options,
      tone: 'warning',
      titleKey: options.titleKey ?? 'feedback.warning',
      confirmLabelKey: options.confirmLabelKey ?? 'common.confirm',
    });
  }

  /**
   * Informational confirmation (Process explanation, external sync, proceed acknowledgement).
   * Displays sky-blue info styling.
   */
  confirmInfo(
    messageKey: string,
    messageParams?: Record<string, string | number>,
    options: Omit<ConfirmationOptions, 'tone'> = {},
  ): Observable<boolean> {
    return this.confirm(messageKey, messageParams, {
      ...options,
      tone: 'info',
      titleKey: options.titleKey ?? 'feedback.info',
      confirmLabelKey: options.confirmLabelKey ?? 'common.confirm',
    });
  }

  resolve(confirmed: boolean): void {
    const result = this.activeResult;
    if (!result) {
      return;
    }

    this.activeResult = null;
    this.dialogSubject.next(null);
    result.next(confirmed);
    result.complete();
  }
}
