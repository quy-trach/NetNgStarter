import { DOCUMENT } from '@angular/common';
import {
  Component,
  EventEmitter,
  HostListener,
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

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['isOpen']) {
      this.toggleScrollLock(this.isOpen);
    }
  }

  ngOnDestroy(): void {
    this.toggleScrollLock(false);
  }

  onClose(): void {
    this.close.emit();
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    if (this.isOpen && this.closeOnEscape) {
      this.onClose();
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
