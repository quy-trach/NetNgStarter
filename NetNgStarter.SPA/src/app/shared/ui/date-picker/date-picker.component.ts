import {
  Component,
  ElementRef,
  EventEmitter,
  HostListener,
  Input,
  OnChanges,
  Output,
  SimpleChanges,
  forwardRef,
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';

export interface CalendarCell {
  day: number;
  month: number; // 1..12
  year: number;
  iso: string; // yyyy-MM-dd
  isCurrentMonth: boolean;
  isToday: boolean;
  isSelected: boolean;
  isDisabled: boolean;
}

export type DatePickerViewMode = 'days' | 'months' | 'years';

@Component({
  selector: 'app-date-picker',
  templateUrl: './date-picker.component.html',
  styleUrl: './date-picker.component.scss',
  standalone: false,
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => DatePickerComponent),
      multi: true,
    },
  ],
})
export class DatePickerComponent implements ControlValueAccessor, OnChanges {
  @Input() id = '';
  @Input() name = '';
  @Input() placeholder = 'datePicker.placeholder';
  @Input() icon = 'bi-calendar-event';
  @Input() minDate: string | null = null;
  @Input() maxDate: string | null = null;
  @Input() disabled = false;
  @Input() isInvalid = false;
  @Input() required = false;
  @Input() allowClear = true;
  @Input() valueFormat: 'iso' | 'dmy' = 'iso';

  @Output() valueChange = new EventEmitter<string>();

  isOpen = false;
  viewMode: DatePickerViewMode = 'days';

  displayText = '';
  selectedIso = ''; // Always stored internally as 'yyyy-MM-dd'

  viewYear = new Date().getFullYear();
  viewMonth = new Date().getMonth() + 1; // 1..12
  yearRangeStart = Math.floor(new Date().getFullYear() / 12) * 12;

  calendarCells: CalendarCell[] = [];
  readonly weekdayKeys = ['mon', 'tue', 'wed', 'thu', 'fri', 'sat', 'sun'];
  readonly monthNumbers = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12];

  private onChange: (val: string) => void = () => {};
  private onTouched: () => void = () => {};

  constructor(private readonly elementRef: ElementRef<HTMLElement>) {
    this.buildCalendar();
  }

  get yearRangeList(): number[] {
    return Array.from({ length: 12 }, (_, idx) => this.yearRangeStart + idx);
  }

  get isTodayDisabled(): boolean {
    const todayIso = this.getTodayIso();
    return this.isIsoOutOfBounds(todayIso);
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['minDate'] || changes['maxDate']) {
      this.buildCalendar();
    }
  }

  togglePopup(event?: Event): void {
    event?.stopPropagation();
    if (this.disabled) return;
    if (this.isOpen) {
      this.closePopup();
    } else {
      this.openPopup();
    }
  }

  openPopup(): void {
    if (this.disabled) return;
    this.viewMode = 'days';
    const parsed = this.parseToYmd(this.selectedIso);
    if (parsed) {
      this.viewYear = parsed.year;
      this.viewMonth = parsed.month;
    } else {
      const now = new Date();
      this.viewYear = now.getFullYear();
      this.viewMonth = now.getMonth() + 1;
    }
    this.yearRangeStart = Math.floor(this.viewYear / 12) * 12;
    this.buildCalendar();
    this.isOpen = true;
  }

  closePopup(): void {
    if (!this.isOpen) return;
    this.isOpen = false;
    this.viewMode = 'days';
    this.onTouched();
  }

  toggleViewMode(event: Event): void {
    event.stopPropagation();
    if (this.viewMode === 'days') {
      this.viewMode = 'months';
    } else if (this.viewMode === 'months') {
      this.yearRangeStart = Math.floor(this.viewYear / 12) * 12;
      this.viewMode = 'years';
    } else {
      this.viewMode = 'days';
    }
  }

  prevPeriod(event: Event): void {
    event.stopPropagation();
    if (this.viewMode === 'days') {
      if (this.viewMonth === 1) {
        this.viewMonth = 12;
        this.viewYear--;
      } else {
        this.viewMonth--;
      }
      this.buildCalendar();
    } else if (this.viewMode === 'months') {
      this.viewYear--;
    } else {
      this.yearRangeStart -= 12;
    }
  }

  nextPeriod(event: Event): void {
    event.stopPropagation();
    if (this.viewMode === 'days') {
      if (this.viewMonth === 12) {
        this.viewMonth = 1;
        this.viewYear++;
      } else {
        this.viewMonth++;
      }
      this.buildCalendar();
    } else if (this.viewMode === 'months') {
      this.viewYear++;
    } else {
      this.yearRangeStart += 12;
    }
  }

  selectMonth(month: number, event: Event): void {
    event.stopPropagation();
    this.viewMonth = month;
    this.viewMode = 'days';
    this.buildCalendar();
  }

  selectYear(year: number, event: Event): void {
    event.stopPropagation();
    this.viewYear = year;
    this.viewMode = 'months';
  }

  selectCell(cell: CalendarCell, event: Event): void {
    event.stopPropagation();
    if (cell.isDisabled) return;

    this.applySelectedIso(cell.iso, true);
    this.closePopup();
  }

  selectToday(event: Event): void {
    event.stopPropagation();
    const todayIso = this.getTodayIso();
    if (this.isIsoOutOfBounds(todayIso)) return;

    this.applySelectedIso(todayIso, true);
    this.closePopup();
  }

  clearDate(event: Event): void {
    event.stopPropagation();
    if (this.disabled) return;
    this.selectedIso = '';
    this.displayText = '';
    this.buildCalendar();
    this.onChange('');
    this.valueChange.emit('');
    this.onTouched();
    this.isOpen = false;
  }

  onInputText(event: Event): void {
    const input = event.target as HTMLInputElement;
    const raw = input.value;
    const digits = raw.replace(/\D/g, '').substring(0, 8);

    let formatted = '';
    if (digits.length <= 2) {
      formatted = digits;
    } else if (digits.length <= 4) {
      formatted = `${digits.substring(0, 2)}/${digits.substring(2)}`;
    } else {
      formatted = `${digits.substring(0, 2)}/${digits.substring(2, 4)}/${digits.substring(4)}`;
    }

    this.displayText = formatted;
    input.value = formatted;

    if (digits.length === 0) {
      this.selectedIso = '';
      this.buildCalendar();
      this.onChange('');
      this.valueChange.emit('');
      return;
    }

    if (digits.length === 8) {
      const day = Number(digits.substring(0, 2));
      const month = Number(digits.substring(2, 4));
      const year = Number(digits.substring(4, 8));

      if (this.isValidYmd(year, month, day)) {
        const iso = this.formatIso(year, month, day);
        if (!this.isIsoOutOfBounds(iso)) {
          this.selectedIso = iso;
          this.viewYear = year;
          this.viewMonth = month;
          this.buildCalendar();
          const outVal = this.formatOutput(iso);
          this.onChange(outVal);
          this.valueChange.emit(outVal);
        }
      }
    }
  }

  onInputBlur(): void {
    this.onTouched();
    if (!this.displayText.trim()) {
      if (this.selectedIso) {
        this.selectedIso = '';
        this.onChange('');
        this.valueChange.emit('');
      }
      return;
    }

    // Restore displayText from last valid selectedIso if typed text was incomplete/invalid
    if (this.selectedIso) {
      this.displayText = this.isoToDmy(this.selectedIso);
    } else {
      this.displayText = '';
    }
  }

  writeValue(value: string | null | undefined): void {
    const parsed = this.parseToYmd(value);
    if (parsed) {
      this.selectedIso = this.formatIso(parsed.year, parsed.month, parsed.day);
      this.displayText = this.formatDmy(parsed.year, parsed.month, parsed.day);
      this.viewYear = parsed.year;
      this.viewMonth = parsed.month;
    } else {
      this.selectedIso = '';
      this.displayText = '';
    }
    this.buildCalendar();
  }

  registerOnChange(fn: (val: string) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.disabled = isDisabled;
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    if (!this.isOpen) return;
    const target = event.target as Node | null;
    if (target && !this.elementRef.nativeElement.contains(target)) {
      this.closePopup();
    }
  }

  @HostListener('document:keydown.escape')
  onEscapeKey(): void {
    if (this.isOpen) {
      this.closePopup();
    }
  }

  private applySelectedIso(iso: string, emit: boolean): void {
    this.selectedIso = iso;
    this.displayText = this.isoToDmy(iso);
    const parsed = this.parseToYmd(iso);
    if (parsed) {
      this.viewYear = parsed.year;
      this.viewMonth = parsed.month;
    }
    this.buildCalendar();

    if (emit) {
      const outVal = this.formatOutput(iso);
      this.onChange(outVal);
      this.valueChange.emit(outVal);
    }
  }

  private formatOutput(iso: string): string {
    if (!iso) return '';
    return this.valueFormat === 'dmy' ? this.isoToDmy(iso) : iso;
  }

  private buildCalendar(): void {
    const year = this.viewYear;
    const month = this.viewMonth; // 1..12

    const firstOfMonth = new Date(year, month - 1, 1);
    // Convert Sunday=0..Saturday=6 to Monday=0..Sunday=6
    const startOffset = (firstOfMonth.getDay() + 6) % 7;
    const daysInCurrentMonth = new Date(year, month, 0).getDate();

    const prevMonth = month === 1 ? 12 : month - 1;
    const prevYear = month === 1 ? year - 1 : year;
    const daysInPrevMonth = new Date(prevYear, prevMonth, 0).getDate();

    const nextMonth = month === 12 ? 1 : month + 1;
    const nextYear = month === 12 ? year + 1 : year;

    const todayIso = this.getTodayIso();
    const cells: CalendarCell[] = [];

    // Leading days from previous month
    for (let i = startOffset - 1; i >= 0; i--) {
      const d = daysInPrevMonth - i;
      const iso = this.formatIso(prevYear, prevMonth, d);
      cells.push({
        day: d,
        month: prevMonth,
        year: prevYear,
        iso,
        isCurrentMonth: false,
        isToday: iso === todayIso,
        isSelected: iso === this.selectedIso,
        isDisabled: this.isIsoOutOfBounds(iso),
      });
    }

    // Current month days
    for (let d = 1; d <= daysInCurrentMonth; d++) {
      const iso = this.formatIso(year, month, d);
      cells.push({
        day: d,
        month,
        year,
        iso,
        isCurrentMonth: true,
        isToday: iso === todayIso,
        isSelected: iso === this.selectedIso,
        isDisabled: this.isIsoOutOfBounds(iso),
      });
    }

    // Trailing days from next month to fill 42 cells (6 rows x 7 cols)
    const remaining = 42 - cells.length;
    for (let d = 1; d <= remaining; d++) {
      const iso = this.formatIso(nextYear, nextMonth, d);
      cells.push({
        day: d,
        month: nextMonth,
        year: nextYear,
        iso,
        isCurrentMonth: false,
        isToday: iso === todayIso,
        isSelected: iso === this.selectedIso,
        isDisabled: this.isIsoOutOfBounds(iso),
      });
    }

    this.calendarCells = cells;
  }

  private isIsoOutOfBounds(iso: string): boolean {
    if (!iso) return false;
    const minParsed = this.parseToYmd(this.minDate);
    if (minParsed) {
      const minIso = this.formatIso(minParsed.year, minParsed.month, minParsed.day);
      if (iso < minIso) return true;
    }
    const maxParsed = this.parseToYmd(this.maxDate);
    if (maxParsed) {
      const maxIso = this.formatIso(maxParsed.year, maxParsed.month, maxParsed.day);
      if (iso > maxIso) return true;
    }
    return false;
  }

  private parseToYmd(raw: string | null | undefined): { year: number; month: number; day: number } | null {
    if (!raw || typeof raw !== 'string') return null;
    const trimmed = raw.trim().split('T')[0];

    // Case 1: yyyy-MM-dd
    const isoMatch = /^(\d{4})-(\d{1,2})-(\d{1,2})$/.exec(trimmed);
    if (isoMatch) {
      const year = Number(isoMatch[1]);
      const month = Number(isoMatch[2]);
      const day = Number(isoMatch[3]);
      if (this.isValidYmd(year, month, day)) {
        return { year, month, day };
      }
    }

    // Case 2: dd/MM/yyyy
    const dmyMatch = /^(\d{1,2})\/(\d{1,2})\/(\d{4})$/.exec(trimmed);
    if (dmyMatch) {
      const day = Number(dmyMatch[1]);
      const month = Number(dmyMatch[2]);
      const year = Number(dmyMatch[3]);
      if (this.isValidYmd(year, month, day)) {
        return { year, month, day };
      }
    }

    return null;
  }

  private isValidYmd(year: number, month: number, day: number): boolean {
    if (year < 1900 || year > 2100 || month < 1 || month > 12 || day < 1 || day > 31) {
      return false;
    }
    const dt = new Date(year, month - 1, day);
    return dt.getFullYear() === year && dt.getMonth() === month - 1 && dt.getDate() === day;
  }

  private formatIso(year: number, month: number, day: number): string {
    return `${year}-${String(month).padStart(2, '0')}-${String(day).padStart(2, '0')}`;
  }

  private formatDmy(year: number, month: number, day: number): string {
    return `${String(day).padStart(2, '0')}/${String(month).padStart(2, '0')}/${year}`;
  }

  private isoToDmy(iso: string): string {
    const parsed = this.parseToYmd(iso);
    if (!parsed) return '';
    return this.formatDmy(parsed.year, parsed.month, parsed.day);
  }

  private getTodayIso(): string {
    const now = new Date();
    return this.formatIso(now.getFullYear(), now.getMonth() + 1, now.getDate());
  }
}
