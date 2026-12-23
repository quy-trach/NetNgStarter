import { DestroyRef, inject } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { ConfirmationDialogService } from '../feedback/confirmation-dialog.service';
import { ToastNotificationService } from '../feedback/toast-notification.service';
import { CommonService } from '../services/common.service';

export abstract class InjectBase {
  protected readonly router = inject(Router);
  protected readonly route = inject(ActivatedRoute);
  protected readonly translate = inject(TranslateService);
  protected readonly toast = inject(ToastNotificationService);
  protected readonly confirmation = inject(ConfirmationDialogService);
  protected readonly commonService = inject(CommonService);
  protected readonly destroyRef = inject(DestroyRef);
}
