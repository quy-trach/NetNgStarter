import { Component, EventEmitter, Input, Output } from '@angular/core';

@Component({
  selector: 'app-empty-state',
  templateUrl: './empty-state.component.html',
  styleUrl: './empty-state.component.scss',
  standalone: false,
})
export class EmptyStateComponent {
  @Input() icon = 'bi-inbox';
  @Input() title = 'common.noData';
  @Input() message = '';
  @Input() actionText = '';
  @Input() actionIcon = '';
  @Output() actionClick = new EventEmitter<void>();

  onAction(): void {
    this.actionClick.emit();
  }
}
