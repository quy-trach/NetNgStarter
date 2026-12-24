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
} from '@angular/core';

@Component({
  selector: 'app-pagination',
  templateUrl: './pagination.component.html',
  styleUrl: './pagination.component.scss',
  standalone: false,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PaginationComponent implements OnChanges, OnDestroy {
  @Input() currentPage = 1;
  @Input() pageSize = 10;
  @Input() totalItems = 0;
  @Output() pageChange = new EventEmitter<number>();
  @Output() pageSizeChange = new EventEmitter<number>();

  readonly pageSizeOptions = [10, 25, 50, 100];
  isDropdownOpen = false;

  totalPages = 1;
  pages: number[] = [1];
  firstItem = 0;
  lastItem = 0;

  private unlistenDocumentClick: (() => void) | null = null;

  constructor(
    private readonly elementRef: ElementRef<HTMLElement>,
    private readonly renderer: Renderer2,
    private readonly cdr: ChangeDetectorRef,
  ) {
    this.recompute();
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['currentPage'] || changes['pageSize'] || changes['totalItems']) {
      this.recompute();
    }
  }

  ngOnDestroy(): void {
    this.detachClickListener();
  }

  trackByValue(_index: number, value: number): number {
    return value;
  }

  goToPage(page: number): void {
    if (page < 1 || page > this.totalPages || page === this.currentPage) {
      return;
    }
    this.pageChange.emit(page);
  }

  toggleDropdown(): void {
    if (this.isDropdownOpen) {
      this.closeDropdown();
    } else {
      this.isDropdownOpen = true;
      this.attachClickListener();
    }
  }

  selectPageSize(size: number): void {
    this.closeDropdown();
    if (size !== this.pageSize) {
      this.pageSizeChange.emit(size);
    }
  }

  private closeDropdown(): void {
    if (!this.isDropdownOpen) return;
    this.isDropdownOpen = false;
    this.detachClickListener();
    this.cdr.markForCheck();
  }

  private recompute(): void {
    const safePageSize = Math.max(1, this.pageSize || 10);
    this.totalPages = Math.max(1, Math.ceil(this.totalItems / safePageSize));

    if (this.totalPages <= 1) {
      this.pages = [1];
    } else {
      const start = Math.max(1, Math.min(this.currentPage - 2, this.totalPages - 4));
      const end = Math.min(this.totalPages, start + 4);
      this.pages = Array.from({ length: end - start + 1 }, (_, index) => start + index);
    }

    this.firstItem = this.totalItems === 0 ? 0 : (this.currentPage - 1) * safePageSize + 1;
    this.lastItem = Math.min(this.currentPage * safePageSize, this.totalItems);
  }

  private attachClickListener(): void {
    this.detachClickListener();
    this.unlistenDocumentClick = this.renderer.listen('document', 'click', (event: MouseEvent) => {
      const target = event.target as Node | null;
      if (target && !this.elementRef.nativeElement.contains(target)) {
        this.closeDropdown();
      }
    });
  }

  private detachClickListener(): void {
    if (this.unlistenDocumentClick) {
      this.unlistenDocumentClick();
      this.unlistenDocumentClick = null;
    }
  }
}
