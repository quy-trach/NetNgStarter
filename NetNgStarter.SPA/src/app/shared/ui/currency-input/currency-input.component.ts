import {
  Component,
  DestroyRef,
  ElementRef,
  EventEmitter,
  Input,
  OnInit,
  Output,
  ViewChild,
  forwardRef,
  inject,
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslateService } from '@ngx-translate/core';
import { convertCurrencyToWords } from '../../../core/utilities/currency-words.util';

@Component({
  selector: 'app-currency-input',
  templateUrl: './currency-input.component.html',
  styleUrl: './currency-input.component.scss',
  standalone: false,
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => CurrencyInputComponent),
      multi: true,
    },
  ],
})
export class CurrencyInputComponent implements ControlValueAccessor, OnInit {
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);

  @ViewChild('inputEl', { static: false }) inputEl?: ElementRef<HTMLInputElement>;

  @Input() id = '';
  @Input() name = '';
  @Input() placeholder = '0';
  @Input() unit = 'VNĐ';
  @Input() icon = 'bi-cash-stack';
  @Input() showWords = true;
  @Input() allowZero = false;
  @Input() min = 0;
  @Input() max = Number.MAX_SAFE_INTEGER;
  @Input() isInvalid = false;
  @Input() disabled = false;
  @Input() required = false;

  @Output() valueChange = new EventEmitter<number | null>();

  formattedValue = '';
  numericValue: number | null = null;
  words = '';

  onChange: (val: number | null) => void = () => {};
  onTouched: () => void = () => {};

  get currentLang(): string {
    const current = typeof this.translate.currentLang === 'function'
      ? (this.translate.currentLang as () => string | null)()
      : (this.translate.currentLang as unknown as string);
    return current || localStorage.getItem('app.language') || 'vi';
  }

  ngOnInit(): void {
    this.translate.onLangChange
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.updateWords();
      });
  }

  // --- ControlValueAccessor Implementation ---
  writeValue(value: number | null | undefined): void {
    if (value === null || value === undefined || isNaN(value)) {
      this.numericValue = null;
      this.formattedValue = '';
    } else {
      this.numericValue = Math.floor(value);
      this.formattedValue = this.formatNumber(this.numericValue);
    }
    this.updateWords();
  }

  registerOnChange(fn: (val: number | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.disabled = isDisabled;
  }

  // --- Input & Keyboard Handlers ---
  onInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    const originalValue = input.value;
    const selectionStart = input.selectionStart ?? originalValue.length;

    // Count how many numeric digits were before the cursor position
    const digitsBeforeCursor = originalValue.slice(0, selectionStart).replace(/[^0-9]/g, '').length;

    // Sanitize input: extract purely digits
    let digits = originalValue.replace(/[^0-9]/g, '');

    // Edge Case: Strip leading zeros (e.g. "0500000" -> "500000", but keep "0" if allowZero)
    if (digits.length > 1 && digits.startsWith('0')) {
      digits = digits.replace(/^0+/, '') || (this.allowZero ? '0' : '');
    }

    if (!digits) {
      this.numericValue = this.allowZero && originalValue.trim() === '0' ? 0 : null;
      this.formattedValue = this.numericValue !== null ? '0' : '';
      input.value = this.formattedValue;
      this.onChange(this.numericValue);
      this.valueChange.emit(this.numericValue);
      this.updateWords();
      return;
    }

    let parsed = parseInt(digits, 10);
    if (isNaN(parsed)) {
      parsed = 0;
    }

    // Edge Case: If exceeding max, REJECT the input and keep previous valid state
    // (Never mutate user input into a completely different number like 999999999999)
    if (this.max !== undefined && parsed > this.max) {
      input.value = this.formattedValue;
      const prevCursor = Math.min(this.formattedValue.length, Math.max(0, selectionStart - 1));
      input.setSelectionRange(prevCursor, prevCursor);
      return;
    }

    this.numericValue = parsed;
    const formatted = this.formatNumber(parsed);
    this.formattedValue = formatted;
    input.value = formatted;

    // Restore caret position intuitively
    let newCursorPos = 0;
    let countedDigits = 0;
    for (let i = 0; i < formatted.length; i++) {
      if (/[0-9]/.test(formatted[i])) {
        countedDigits++;
      }
      if (countedDigits === digitsBeforeCursor) {
        newCursorPos = i + 1;
        break;
      }
    }
    if (digitsBeforeCursor === 0) {
      newCursorPos = 0;
    } else if (newCursorPos === 0) {
      newCursorPos = formatted.length;
    }

    input.setSelectionRange(newCursorPos, newCursorPos);

    this.onChange(this.numericValue);
    this.valueChange.emit(this.numericValue);
    this.updateWords();
  }

  onBlur(): void {
    this.onTouched();
  }

  onPaste(event: ClipboardEvent): void {
    event.preventDefault();
    const pasted = event.clipboardData?.getData('text') ?? '';
    let digits = pasted.replace(/[^0-9]/g, '');
    if (digits.length > 1 && digits.startsWith('0')) {
      digits = digits.replace(/^0+/, '') || (this.allowZero ? '0' : '');
    }
    if (!digits) return;

    let parsed = parseInt(digits, 10);
    if (this.max !== undefined && parsed > this.max) {
      return; // Reject pasted value if it exceeds maximum limit
    }

    this.numericValue = parsed;
    this.formattedValue = this.formatNumber(parsed);
    if (this.inputEl) {
      this.inputEl.nativeElement.value = this.formattedValue;
    }
    this.onChange(this.numericValue);
    this.valueChange.emit(this.numericValue);
    this.updateWords();
  }

  private formatNumber(val: number): string {
    return val.toLocaleString('en-US');
  }

  private updateWords(): void {
    if (!this.showWords || this.numericValue === null || this.numericValue === undefined || this.numericValue <= 0) {
      this.words = '';
      return;
    }
    this.words = convertCurrencyToWords(this.numericValue, this.currentLang, this.unit);
  }
}
