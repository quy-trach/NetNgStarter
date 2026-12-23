export type ConfirmationTone = 'primary' | 'danger' | 'warning' | 'info';

export interface ConfirmationDialog {
  titleKey: string;
  messageKey: string;
  messageParams?: Record<string, string | number>;
  confirmLabelKey: string;
  cancelLabelKey: string;
  tone: ConfirmationTone;
}

export interface ConfirmationOptions {
  titleKey?: string;
  confirmLabelKey?: string;
  cancelLabelKey?: string;
  tone?: ConfirmationTone;
}

export type ToastType = 'success' | 'error' | 'warning' | 'info';

export interface ToastNotification {
  id: number;
  type: ToastType;
  title: string;
  message: string;
}
