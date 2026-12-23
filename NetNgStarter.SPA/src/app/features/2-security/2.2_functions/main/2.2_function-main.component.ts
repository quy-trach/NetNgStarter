import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { InjectBase } from '../../../../core/utilities/inject-base';
import {
  Function_Memory,
  Function_Pagination,
  Function_Param,
  S_2_2_FunctionService,
} from '../../../../core/services/2-security/s_2_2_function.service';
import { FunctionCatalogItem } from '../../../../core/models/2-security';
import { SelectOption } from '../../../../shared/ui/custom-select/custom-select.component';

@Component({
  selector: 'app-function-main',
  templateUrl: './2.2_function-main.component.html',
  styleUrl: './2.2_function-main.component.scss',
  standalone: false,
})
export class FunctionMainComponent extends InjectBase implements OnInit, OnDestroy {
  readonly service = inject(S_2_2_FunctionService);

  functions: FunctionCatalogItem[] = [];
  loading = false;
  hasLoaded = false;
  deactivatingFunctionId: number | null = null;
  confirmingFunctionId: number | null = null;
  errorMessage = '';

  pagination: Function_Pagination = {
    pageNumber: 1,
    pageSize: 10,
    totalCount: 0,
  };

  param: Function_Param = {
    searchKeyword: '',
    statusFilter: 'all',
    typeFilter: 'all',
  };

  readonly typeOptions: SelectOption[] = [
    { value: 'all', label: 'common.all' },
    { value: 'MODULE', label: 'MODULE' },
    { value: 'FEATURE', label: 'FEATURE' },
    { value: 'ADMIN', label: 'ADMIN' },
  ];

  readonly statusOptions: SelectOption[] = [
    { value: 'all', label: 'common.all' },
    { value: 'active', label: 'common.active' },
    { value: 'inactive', label: 'common.inactive' },
  ];

  get searchKeyword(): string {return this.param.searchKeyword;}
  set searchKeyword(v: string) {this.param.searchKeyword = v;}

  get statusFilter(): string {return this.param.statusFilter;}
  set statusFilter(v: string) {this.param.statusFilter = v;}

  get typeFilter(): string {return this.param.typeFilter;}
  set typeFilter(v: string) {this.param.typeFilter = v;}

  get isFiltered(): boolean {
    return (
      !!this.param.searchKeyword?.trim() ||
      (this.param.statusFilter !== 'all' && !!this.param.statusFilter) ||
      (this.param.typeFilter !== 'all' && !!this.param.typeFilter)
    );
  }

  get currentPage(): number {return this.pagination.pageNumber;}
  set currentPage(v: number) {this.pagination.pageNumber = v;}

  get pageSize(): number {return this.pagination.pageSize;}
  set pageSize(v: number) {this.pagination.pageSize = v;}

  get totalItems(): number {return this.filteredFunctions.length;}

  get filteredFunctions(): FunctionCatalogItem[] {
    const keyword = this.param.searchKeyword.trim().toLowerCase();
    return this.functions.filter((item) => {
      const matchesKeyword =
        !keyword ||
        item.functionCode.toLowerCase().includes(keyword) ||
        item.nameVi.toLowerCase().includes(keyword) ||
        item.nameEn.toLowerCase().includes(keyword) ||
        (item.route && item.route.toLowerCase().includes(keyword));

      const matchesStatus =
        this.param.statusFilter === 'all' ||
        (this.param.statusFilter === 'active' && item.isActive) ||
        (this.param.statusFilter === 'inactive' && !item.isActive);

      const matchesType =
        this.param.typeFilter === 'all' || item.functionType === this.param.typeFilter;

      return matchesKeyword && matchesStatus && matchesType;
    });
  }

  get pagedFunctions(): FunctionCatalogItem[] {
    const start = (this.pagination.pageNumber - 1) * this.pagination.pageSize;
    return this.filteredFunctions.slice(start, start + this.pagination.pageSize);
  }

  ngOnInit(): void {
    this.getSource();
  }

  ngOnDestroy(): void {
    const source: Function_Memory = {
      pagination: this.pagination,
      param: this.param,
      selectedData: null,
      data: this.functions,
    };
    this.service.setSource(source);
  }

  getSource(): void {
    const source = this.service.FunctionSource();
    this.param = { ...source.param };
    this.pagination = { ...source.pagination };
    this.functions = [...source.data];
    if (this.functions.length > 0) {
      this.hasLoaded = true;
    }

    this.loadFunctions();
  }

  loadFunctions(): void {
    this.loading = true;
    this.errorMessage = '';
    this.service
      .getFunctions()
      .pipe(
        finalize(() => {
          this.loading = false;
          this.hasLoaded = true;
        }),
      )
      .subscribe({
        next: (functions) => {
          this.functions = functions;
          this.pagination.totalCount = functions.length;
        },
        error: (error: HttpErrorResponse) => {
          this.errorMessage = this.toast.handleHttpError(error, {}, 'common.errors.loadFailed');
        },
      });
  }

  applySearch(): void {
    this.pagination.pageNumber = 1;
  }

  resetFilter(): void {
    this.param.searchKeyword = '';
    this.param.statusFilter = 'all';
    this.param.typeFilter = 'all';
    this.pagination.pageNumber = 1;
  }

  parentName(item: FunctionCatalogItem): string {
    if (item.parentFunctionId === null) {
      return '–';
    }
    const parent = this.functions.find(
      (candidate) => candidate.functionId === item.parentFunctionId,
    );
    if (!parent) return '–';
    return this.commonService.currentLanguage === 'en'
      ? (parent.nameEn || parent.nameVi)
      : parent.nameVi;
  }

  deactivateFunction(item: FunctionCatalogItem): void {
    if (this.confirmingFunctionId !== null || this.deactivatingFunctionId !== null) {
      return;
    }

    this.confirmingFunctionId = item.functionId;
    const functionName = this.commonService.currentLanguage === 'en'
      ? (item.nameEn || item.nameVi)
      : item.nameVi;
    this.confirmation
      .confirm(
        'security.functions.messages.confirmDeactivate',
        { name: functionName },
        { tone: 'danger', confirmLabelKey: 'common.deactivate' },
      )
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => (this.confirmingFunctionId = null)),
      )
      .subscribe((confirmed) => {
        if (confirmed) {
          this.deactivateConfirmedFunction(item);
        }
      });
  }

  private deactivateConfirmedFunction(item: FunctionCatalogItem): void {
    this.deactivatingFunctionId = item.functionId;
    this.errorMessage = '';
    this.service
      .deactivateFunction(item.functionId)
      .pipe(finalize(() => (this.deactivatingFunctionId = null)))
      .subscribe({
        next: () => {
          this.toast.success('common.messages.deactivateSuccess');
          this.loadFunctions();
        },
        error: (error: HttpErrorResponse) => {
          this.toast.handleHttpError(
            error,
            { 409: 'security.functions.messages.deactivateConflict' },
            'common.errors.deleteFailed',
          );
        },
      });
  }

  changePage(page: number): void {
    this.pagination.pageNumber = page;
  }

  changePageSize(pageSize: number): void {
    this.pagination.pageSize = pageSize;
    this.pagination.pageNumber = 1;
  }

  navigateCreate(): void {
    void this.router.navigateByUrl('/security/functions/new');
  }

  trackByFunctionId(_index: number, item: FunctionCatalogItem): number {
    return item.functionId;
  }
}
