import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { ToastNotificationService } from '../../../core/feedback/toast-notification.service';
import { SelectOption } from '../../../shared/ui/custom-select/custom-select.component';

export interface TemplateFormData {
  id?: number;
  code: string;
  name: string;
  category: string;
  description: string;
  isActive: boolean;
}

@Component({
  selector: 'app-template-form',
  templateUrl: './template-form.component.html',
  standalone: false,
})
export class TemplateFormComponent implements OnInit {
  mode: 'create' | 'edit' | 'view' = 'create';
  id: number | null = null;
  loading = false;
  saving = false;
  submitted = false;

  readonly categoryOptions: SelectOption[] = [
    { value: '', label: '-- Chọn phân loại --' },
    { value: 'CAT_1', label: 'Loại 1' },
    { value: 'CAT_2', label: 'Loại 2' },
  ];
  errorMessage = '';

  form: TemplateFormData = {
    code: '',
    name: '',
    category: '',
    description: '',
    isActive: true,
  };

  constructor(
    private readonly route: ActivatedRoute,
    private readonly router: Router,
    private readonly toast: ToastNotificationService,
  ) {}

  get isReadOnly(): boolean {
    return this.mode === 'view';
  }

  get pageTitle(): string {
    switch (this.mode) {
      case 'create':
        return 'Thêm mới bản ghi';
      case 'edit':
        return 'Chỉnh sửa bản ghi';
      case 'view':
        return 'Chi tiết bản ghi';
    }
  }

  ngOnInit(): void {
    this.mode = (this.route.snapshot.data['mode'] as 'create' | 'edit' | 'view') ?? 'create';
    const rawId = this.route.snapshot.params['id'];
    if (rawId) {
      this.id = Number(rawId);
      this.loadDetail(this.id);
    }
  }

  loadDetail(id: number): void {
    this.loading = true;
    // TODO: Gọi API lấy chi tiết qua Service
    // this.service.getById(id).pipe(finalize(() => this.loading = false)).subscribe({
    //   next: (res) => this.form = res,
    //   error: (err) => this.errorMessage = this.toast.handleHttpError(err, {}, 'common.errors.loadFailed', false)
    // });
    setTimeout(() => {
      this.loading = false;
    }, 300);
  }

  save(): void {
    this.submitted = true;
    if (this.saving || this.isReadOnly) {
      return;
    }

    if (!this.form.code.trim() || !this.form.name.trim()) {
      return;
    }

    this.saving = true;
    this.errorMessage = '';

    // TODO: Gọi API tạo mới / cập nhật qua Service
    // const op$ = this.mode === 'create' ? this.service.create(this.form) : this.service.update(this.form.id!, this.form);
    // op$.pipe(finalize(() => this.saving = false)).subscribe({
    //   next: () => {
    //     this.toast.success(this.mode === 'create' ? 'common.messages.createSuccess' : 'common.messages.updateSuccess');
    //     this.cancel();
    //   },
    //   error: (err) => {
    //     this.errorMessage = this.toast.handleHttpError(err, { 409: 'feature.duplicateKey' });
    //   }
    // });

    setTimeout(() => {
      this.saving = false;
      this.toast.success(this.mode === 'create' ? 'common.messages.createSuccess' : 'common.messages.updateSuccess');
      this.cancel();
    }, 600);
  }

  switchToEdit(): void {
    if (this.id) {
      void this.router.navigate(['../edit'], {
        relativeTo: this.route,
        queryParams: { from: 'view' },
      });
    }
  }

  edit(): void {
    this.switchToEdit();
  }

  cancel(): void {
    const fromView = this.route.snapshot.queryParamMap.get('from') === 'view';
    if (this.mode === 'edit' && this.id && fromView) {
      void this.router.navigate(['../view'], { relativeTo: this.route });
      return;
    }
    if (this.mode === 'create') {
      void this.router.navigate(['../'], { relativeTo: this.route });
    } else {
      void this.router.navigate(['../../'], { relativeTo: this.route });
    }
  }
}
