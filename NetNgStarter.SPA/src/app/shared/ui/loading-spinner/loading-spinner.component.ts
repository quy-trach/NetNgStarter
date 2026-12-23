import { Component, HostBinding, Input } from '@angular/core';

@Component({
  selector: 'app-loading-spinner',
  templateUrl: './loading-spinner.component.html',
  styleUrl: './loading-spinner.component.scss',
  standalone: false,
})
export class LoadingSpinnerComponent {
  /** I18n label key or text for accessibility & inline display */
  @Input() label = 'common.loading';

  /** Compact mode: keeps inline space to 0 (ideal for buttons & small triggers) */
  @Input() compact = false;

  /** Controls whether inline placeholder text is displayed in non-compact mode */
  @Input() showLabel = true;

  /**
   * If true (default), sticks as a progress bar at the very top of the system/viewport.
   * If false, mounts relative to the top of its parent container.
   */
  @Input() fixed = true;

  /** Thickness of the top progress bar (increased to 5px for clear visibility) */
  @Input() height = '5px';

  /** Accent color (defaults to NetNgStarter brand primary #416d5d) */
  @Input() color = '#416d5d';

  @HostBinding('class.loading-compact')
  get isCompact(): boolean {
    return this.compact;
  }
}
