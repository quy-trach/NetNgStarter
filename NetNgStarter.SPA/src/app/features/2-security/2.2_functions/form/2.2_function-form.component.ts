import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, combineLatest, finalize } from 'rxjs';
import { InjectBase } from '../../../../core/utilities/inject-base';
import { S_2_2_FunctionService } from '../../../../core/services/2-security/s_2_2_function.service';
import { FunctionCatalogItem, FunctionWriteRequest } from '../../../../core/models/2-security';
import { SelectOption } from '../../../../shared/ui/custom-select/custom-select.component';

@Component({
  selector: 'app-function-form',
  templateUrl: './2.2_function-form.component.html',
  styleUrl: './2.2_function-form.component.scss',
  standalone: false,
})
export class FunctionFormComponent extends InjectBase implements OnInit {
  private readonly functionService = inject(S_2_2_FunctionService);

  mode: 'create' | 'edit' | 'view' = 'create';
  functionId: number | null = null;
  functions: FunctionCatalogItem[] = [];
  functionsLoaded = false;
  loading = false;
  saving = false;
  submitted = false;
  errorMessage = '';
  form: FunctionWriteRequest = this.emptyForm();
  private routeFunctionId: string | null = null;

  readonly functionTypeOptions: SelectOption[] = [
    { value: 'MODULE', label: 'MODULE' },
    { value: 'FEATURE', label: 'FEATURE' },
    { value: 'ADMIN', label: 'ADMIN' },
  ];

  get parentFunctionOptions(): SelectOption[] {
    const options: SelectOption[] = [
      { value: null, label: 'security.functions.rootModule' },
    ];
    const isEn = this.commonService.currentLanguage === 'en';
    this.moduleOptions.forEach((parent) => {
      const name = isEn ? parent.nameEn : parent.nameVi;
      options.push({ value: parent.functionId, label: `${parent.functionCode} - ${name}` });
    });
    return options;
  }

  get moduleOptions(): FunctionCatalogItem[] {
    return this.functions.filter((item) =>
      item.parentFunctionId === null && item.functionType === 'MODULE' && item.isActive);
  }

  get isReadOnly(): boolean {
    return this.mode === 'view';
  }

  ngOnInit(): void {
    combineLatest([this.route.data, this.route.paramMap])
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(([data, params]) => {
        const mode = data['mode'];
        this.mode = mode === 'edit' || mode === 'view' ? mode : 'create';
        this.routeFunctionId = params.get('functionId');
        if (this.functionsLoaded) {
          this.loadRouteFunction(this.routeFunctionId);
        }
      });

    this.loadFunctions();
  }

  loadFunctions(): void {
    this.loading = true;
    this.errorMessage = '';
    this.functionService.getFunctions().pipe(finalize(() => (this.loading = false))).subscribe({
      next: (functions) => {
        this.functions = functions;
        this.functionsLoaded = true;
        this.loadRouteFunction(this.routeFunctionId);
      },
      error: (error: HttpErrorResponse) => {
        this.errorMessage = this.toast.handleHttpError(error, {}, 'common.errors.loadFailed', false);
      },
    });
  }

  saveFunction(): void {
    if (this.isReadOnly || this.saving) {
      return;
    }

    this.submitted = true;

    if (!this.form.functionCode?.trim() || !this.form.nameVi?.trim() || !this.form.nameEn?.trim()) {
      return;
    }

    if (this.mode !== 'create' && this.functionId === null) {
      this.errorMessage = 'security.functions.messages.notFound';
      return;
    }
    this.saving = true;
    const request: FunctionWriteRequest = {
      ...this.form,
      route: this.form.route || null,
      icon: this.form.icon || null,
    };
    let save: Observable<FunctionCatalogItem>;
    if (this.mode === 'create') {
      save = this.functionService.createFunction(request);
    } else if (this.functionId !== null) {
      save = this.functionService.updateFunction(this.functionId, request);
    } else {
      this.errorMessage = 'security.functions.messages.notFound';
      return;
    }

    save.pipe(finalize(() => (this.saving = false))).subscribe({
      next: () => {
        this.toast.success(
          this.mode === 'create'
            ? 'common.messages.createSuccess'
            : 'common.messages.updateSuccess',
        );
        this.functionService.refreshNavigation();
        void this.router.navigateByUrl('/security/functions');
      },
      error: (error: HttpErrorResponse) => {
        this.errorMessage = this.toast.handleHttpError(error, {
          409: 'security.functions.messages.saveConflict',
          400: 'security.functions.messages.invalidFunction',
          404: 'security.functions.messages.notFound',
        });
      },
    });
  }

  cancel(): void {
    const fromView = this.route.snapshot.queryParamMap.get('from') === 'view';
    if (this.mode === 'edit' && this.functionId !== null && fromView) {
      void this.router.navigate(['/security/functions', this.functionId, 'view']);
      return;
    }
    void this.router.navigateByUrl('/security/functions');
  }

  switchToEdit(): void {
    if (this.functionId !== null) {
      void this.router.navigate(['/security/functions', this.functionId, 'edit'], {
        queryParams: { from: 'view' },
      });
    }
  }

  edit(): void {
    this.switchToEdit();
  }

  private loadRouteFunction(routeFunctionId: string | null): void {
    this.submitted = false;
    if (this.mode === 'create') {
      this.functionId = null;
      this.form = this.emptyForm();
      this.errorMessage = '';
      return;
    }

    const routeId = Number(routeFunctionId);
    const item = this.functions.find((functionItem) => functionItem.functionId === routeId);
    if (!Number.isInteger(routeId) || !item) {
      this.errorMessage = 'security.functions.messages.notFound';
      return;
    }

    this.errorMessage = '';
    this.functionId = item.functionId;
    this.form = {
      functionCode: item.functionCode,
      parentFunctionId: item.parentFunctionId,
      nameVi: item.nameVi,
      nameEn: item.nameEn,
      functionType: item.functionType,
      route: item.route ?? '',
      icon: item.icon ?? '',
      displayOrder: item.displayOrder,
      isActive: item.isActive,
    };
  }

  private emptyForm(): FunctionWriteRequest {
    return {
      functionCode: '',
      parentFunctionId: null,
      nameVi: '',
      nameEn: '',
      functionType: 'FEATURE',
      route: '',
      icon: '',
      displayOrder: 1,
      isActive: true,
    };
  }
}
