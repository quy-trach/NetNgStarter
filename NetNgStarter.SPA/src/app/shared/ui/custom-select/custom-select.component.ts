import {
  ChangeDetectionStrategy,
  ChangeDetectorRef,
  Component,
  ElementRef,
  EventEmitter,
  Input,
  OnChanges,
  OnDestroy,
  Output,
  Renderer2,
  SimpleChanges,
  forwardRef,
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';

export interface SelectOption {
  value: any;
  label: string;
}

@Component({
  selector: 'app-custom-select',
  templateUrl: './custom-select.component.html',
  styleUrl: './custom-select.component.scss',
  standalone: false,
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => CustomSelectComponent),
      multi: true,
    },
  ],
})
export class CustomSelectComponent implements ControlValueAccessor, OnChanges, OnDestroy {
  @Input() options: SelectOption[] = [];
  @Input() placeholder = 'common.select';
  @Input() disabled = false;
  @Output() valueChange = new EventEmitter<any>();

  selectedValue: any = null;
  isOpen = false;
  selectedLabel = 'common.select';
  isPlaceholder = true;

  private unlistenDocumentClick: (() => void) | null = null;
  private unlistenDocumentKeydown: (() => void) | null = null;
  private onChange: (val: any) => void = () => {};
  private onTouched: () => void = () => {};

  constructor(
    private readonly elementRef: ElementRef<HTMLElement>,
    private readonly renderer: Renderer2,
    private readonly cdr: ChangeDetectorRef,
  ) {}

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['options'] || changes['placeholder']) {
      this.syncSelectedDisplay();
    }
  }

  ngOnDestroy(): void {
    this.detachGlobalListeners();
  }

  toggleDropdown(): void {
    if (this.disabled) return;
    if (this.isOpen) {
      this.closeDropdown();
    } else {
      this.isOpen = true;
      this.attachGlobalListeners();
    }
  }

  selectOption(opt: SelectOption): void {
    if (this.selectedValue !== opt.value) {
      this.selectedValue = opt.value;
      this.syncSelectedDisplay();
      this.onChange(this.selectedValue);
      this.valueChange.emit(this.selectedValue);
    }
    this.closeDropdown();
    this.onTouched();
  }

  trackByOptionValue(_index: number, opt: SelectOption): any {
    return opt ? opt.value : _index;
  }

  writeValue(value: any): void {
    this.selectedValue = value;
    this.syncSelectedDisplay();
    this.cdr.markForCheck();
  }

  registerOnChange(fn: any): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: any): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.disabled = isDisabled;
    if (isDisabled && this.isOpen) {
      this.closeDropdown();
    }
    this.cdr.markForCheck();
  }

  private closeDropdown(): void {
    if (!this.isOpen) return;
    this.isOpen = false;
    this.detachGlobalListeners();
    this.cdr.markForCheck();
  }

  private syncSelectedDisplay(): void {
    const selected = this.options.find((opt) => opt.value === this.selectedValue);
    if (selected) {
      this.selectedLabel = selected.label;
      this.isPlaceholder = false;
    } else {
      this.selectedLabel = this.placeholder;
      this.isPlaceholder = true;
    }
  }

  private attachGlobalListeners(): void {
    this.detachGlobalListeners();
    this.unlistenDocumentClick = this.renderer.listen('document', 'click', (event: MouseEvent) => {
      const target = event.target as Node | null;
      if (target && !this.elementRef.nativeElement.contains(target)) {
        this.closeDropdown();
      }
    });
    this.unlistenDocumentKeydown = this.renderer.listen(
      'document',
      'keydown.escape',
      () => this.closeDropdown(),
    );
  }

  private detachGlobalListeners(): void {
    if (this.unlistenDocumentClick) {
      this.unlistenDocumentClick();
      this.unlistenDocumentClick = null;
    }
    if (this.unlistenDocumentKeydown) {
      this.unlistenDocumentKeydown();
      this.unlistenDocumentKeydown = null;
    }
  }
}
