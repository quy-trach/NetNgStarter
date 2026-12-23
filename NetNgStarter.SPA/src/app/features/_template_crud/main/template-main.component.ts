import { Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ConfirmationDialogService } from '../../../core/feedback/confirmation-dialog.service';
import { ToastNotificationService } from '../../../core/feedback/toast-notification.service';
import { SelectOption } from '../../../shared/ui/custom-select/custom-select.component';

export interface TemplateItem {
  id: number;
  code: string;
  name: string;
  description: string;
  category: string;
  isActive: boolean;
  createdAt: string;
}

@Component({
  selector: 'app-template-main',
  templateUrl: './template-main.component.html',
  styleUrl: './template-main.component.scss',
  standalone: false,
})
export class TemplateMainComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  items: TemplateItem[] = [];
  loading = false;
  errorMessage = '';
  currentPage = 1;
  pageSize = 10;

  // Search & Filter
  searchKeyword = '';
  statusFilter = 'all';

  readonly statusOptions: SelectOption[] = [
    { value: 'all', label: 'common.all' },
    { value: 'active', label: 'common.active' },
    { value: 'inactive', label: 'common.inactive' },
  ];

  constructor(
    private readonly toast: ToastNotificationService,
    private readonly confirmation: ConfirmationDialogService,
  ) {}

  get filteredItems(): TemplateItem[] {
    const keyword = this.searchKeyword.trim().toLowerCase();
    return this.items.filter((item) => {
      const matchesKeyword =
        !keyword ||
        item.code.toLowerCase().includes(keyword) ||
        item.name.toLowerCase().includes(keyword) ||
        item.description.toLowerCase().includes(keyword);

      const matchesStatus =
        this.statusFilter === 'all' ||
        (this.statusFilter === 'active' && item.isActive) ||
        (this.statusFilter === 'inactive' && !item.isActive);

      return matchesKeyword && matchesStatus;
    });
  }

  get totalItems(): number {
    return this.filteredItems.length;
  }

  get pagedItems(): TemplateItem[] {
    const start = (this.currentPage - 1) * this.pageSize;
    return this.filteredItems.slice(start, start + this.pageSize);
  }

  ngOnInit(): void {
    this.loadData();
  }

  loadData(): void {
    this.loading = true;
    this.errorMessage = '';

    // TODO: Gọi API lấy dữ liệu qua Service
    // this.service.getAll().pipe(finalize(() => this.loading = false)).subscribe({
    //   next: (data) => { this.items = data; this.currentPage = 1; },
    //   error: (err) => this.errorMessage = this.toast.handleHttpError(err, {}, 'common.errors.loadFailed')
    // });

    setTimeout(() => {
      this.items = [
        {
          id: 1,
          code: 'TMPL-001',
          name: 'Bản ghi mẫu số 1',
          description: 'Mô tả chi tiết cho bản ghi mẫu số 1',
          category: 'CAT_A',
          isActive: true,
          createdAt: new Date().toISOString(),
        },
        {
          id: 2,
          code: 'TMPL-002',
          name: 'Bản ghi mẫu số 2',
          description: 'Mô tả chi tiết cho bản ghi mẫu số 2',
          category: 'CAT_B',
          isActive: false,
          createdAt: new Date().toISOString(),
        },
      ];
      this.loading = false;
    }, 400);
  }

  applySearch(): void {
    this.currentPage = 1;
  }

  resetFilter(): void {
    this.searchKeyword = '';
    this.statusFilter = 'all';
    this.currentPage = 1;
  }

  changePage(page: number): void {
    this.currentPage = page;
  }

  changePageSize(size: number): void {
    this.pageSize = size;
    this.currentPage = 1;
  }

  deleteItem(item: TemplateItem): void {
    this.confirmation
      .confirm(
        'templateCrud.messages.confirmDelete',
        { name: item.name },
        { tone: 'danger', confirmLabelKey: 'common.deactivate' },
      )
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((confirmed: boolean) => {
        if (!confirmed) {
          return;
        }

        // TODO: Gọi API ngừng hoạt động qua Service
        // this.service.deactivate(item.id).subscribe({
        //   next: () => {
        //     this.toast.success('common.messages.deactivateSuccess');
        //     this.loadData();
        //   },
        //   error: (err) => this.toast.handleHttpError(err, {}, 'common.errors.deleteFailed')
        // });

        item.isActive = false;
        this.toast.success('common.messages.deactivateSuccess');
      });
  }
}
