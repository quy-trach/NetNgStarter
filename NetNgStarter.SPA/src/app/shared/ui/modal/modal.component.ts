import { DOCUMENT } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  EventEmitter,
  Input,
  OnChanges,
  OnDestroy,
  Output,
  Renderer2,
  SimpleChanges,
  inject,
} from '@angular/core';

@Component({
  selector: 'app-modal',
  templateUrl: './modal.component.html',
  styleUrl: './modal.component.scss',
  standalone: false,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ModalComponent implements OnChanges, OnDestroy {
  private readonly renderer = inject(Renderer2);
  private readonly document = inject(DOCUMENT);

  @Input() isOpen = false;
  @Input() size: 'sm' | 'md' | 'lg' | 'xl' = 'md';
  @Input() title?: string;
  @Input() titleKey = '';
  @Input() subtitle = '';
  @Input() icon = '';
  @Input() tone: 'primary' | 'info' | 'warning' | 'danger' = 'primary';
  @Input() showFooter = true;
  @Input() closeOnEscape = false;

  @Output() close = new EventEmitter<void>();

  private unlistenEscape: (() => void) | null = null;

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['isOpen'] || changes['closeOnEscape']) {
      this.toggleScrollLock(this.isOpen);
      this.syncEscapeListener();
    }
  }

  ngOnDestroy(): void {
    this.toggleScrollLock(false);
    this.detachEscapeListener();
  }

  onClose(): void {
    this.close.emit();
  }

  private syncEscapeListener(): void {
    if (this.isOpen && this.closeOnEscape) {
      if (!this.unlistenEscape) {
        this.unlistenEscape = this.renderer.listen('document', 'keydown.escape', () => {
          this.onClose();
        });
      }
    } else {
      this.detachEscapeListener();
    }
  }

  private detachEscapeListener(): void {
    if (this.unlistenEscape) {
      this.unlistenEscape();
      this.unlistenEscape = null;
    }
  }

  private toggleScrollLock(lock: boolean): void {
    const body = this.document.body;
    const docEl = this.document.documentElement;

    if (lock) {
      this.renderer.addClass(body, 'dialog-open');
      this.renderer.addClass(docEl, 'dialog-open');
    } else {
      this.renderer.removeClass(body, 'dialog-open');
      this.renderer.removeClass(docEl, 'dialog-open');
    }
  }
}
