import {
  Component,
  ElementRef,
  HostListener,
  Inject,
  OnDestroy,
  Renderer2,
  ViewChild,
} from '@angular/core';
import { DOCUMENT } from '@angular/common';
import { Subscription } from 'rxjs';
import { ConfirmationDialog, ConfirmationDialogService } from '../../../core/feedback/confirmation-dialog.service';

@Component({
  selector: 'app-confirmation-dialog-host',
  templateUrl: './confirmation-dialog-host.component.html',
  styleUrl: './confirmation-dialog-host.component.scss',
  standalone: false,
})
export class ConfirmationDialogHostComponent implements OnDestroy {
  @ViewChild('cancelButton')
  set cancelButton(button: ElementRef<HTMLButtonElement> | undefined) {
    if (this.dialog?.tone === 'danger' || this.dialog?.tone === 'warning') {
      setTimeout(() => button?.nativeElement.focus(), 0);
    }
  }

  @ViewChild('confirmButton')
  set confirmButton(button: ElementRef<HTMLButtonElement> | undefined) {
    if (this.dialog?.tone === 'primary' || this.dialog?.tone === 'info') {
      setTimeout(() => button?.nativeElement.focus(), 0);
    }
  }

  dialog: ConfirmationDialog | null = null;
  private readonly sub: Subscription;

  constructor(
    private readonly confirmation: ConfirmationDialogService,
    private readonly renderer: Renderer2,
    @Inject(DOCUMENT) private readonly document: Document,
  ) {
    this.sub = this.confirmation.dialog$.subscribe((dialog) => {
      this.dialog = dialog;
      this.toggleScrollLock(!!dialog);
    });
  }

  resolve(confirmed: boolean): void {
    this.confirmation.resolve(confirmed);
  }

  @HostListener('document:keydown.escape')
  cancelOnEscape(): void {
    if (this.dialog) {
      this.resolve(false);
    }
  }

  ngOnDestroy(): void {
    this.sub.unsubscribe();
    this.toggleScrollLock(false);
  }

  private toggleScrollLock(lock: boolean): void {
    const body = this.document.body;
    const docEl = this.document.documentElement;

    if (lock) {
      this.renderer.addClass(body, 'dialog-open');
      this.renderer.setStyle(body, 'overflow', 'hidden');
      this.renderer.setStyle(docEl, 'overflow', 'hidden');
      this.renderer.setStyle(body, 'touch-action', 'none');
    } else {
      this.renderer.removeClass(body, 'dialog-open');
      this.renderer.removeStyle(body, 'overflow');
      this.renderer.removeStyle(docEl, 'overflow');
      this.renderer.removeStyle(body, 'touch-action');
    }
  }
}
