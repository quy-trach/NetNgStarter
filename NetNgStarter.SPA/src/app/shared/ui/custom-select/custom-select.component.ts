import { Component, ElementRef, EventEmitter, forwardRef, HostListener, Input, Output } from '@angular/core';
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
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => CustomSelectComponent),
      multi: true,
    },
  ],
})
export class CustomSelectComponent implements ControlValueAccessor {
  @Input() options: SelectOption[] = [];
  @Input() placeholder = 'common.select';
  @Input() disabled = false;
  @Output() valueChange = new EventEmitter<any>();

  selectedValue: any = null;
  isOpen = false;

  private onChange: (val: any) => void = () => {};
  private onTouched: () => void = () => {};

  constructor(private readonly elementRef: ElementRef) {}

  get selectedLabel(): string {
    const selected = this.options.find((opt) => opt.value === this.selectedValue);
    if (selected) {
      return selected.label;
    }
    return this.placeholder;
  }

  get isPlaceholder(): boolean {
    return !this.options.some((opt) => opt.value === this.selectedValue);
  }

  toggleDropdown(): void {
    if (this.disabled) return;
    this.isOpen = !this.isOpen;
  }

  selectOption(opt: SelectOption): void {
    if (this.selectedValue !== opt.value) {
      this.selectedValue = opt.value;
      this.onChange(this.selectedValue);
      this.valueChange.emit(this.selectedValue);
    }
    this.isOpen = false;
    this.onTouched();
  }

  trackByOptionValue(_index: number, opt: SelectOption): any {
    return opt ? opt.value : _index;
  }

  writeValue(value: any): void {
    this.selectedValue = value;
  }

  registerOnChange(fn: any): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: any): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.disabled = isDisabled;
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    if (!this.elementRef.nativeElement.contains(event.target)) {
      this.isOpen = false;
    }
  }
}
