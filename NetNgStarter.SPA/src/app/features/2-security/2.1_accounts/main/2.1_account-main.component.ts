import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { finalize } from 'rxjs';
import { InjectBase } from '../../../../core/utilities/inject-base';
import {
  Account_Memory,
  Account_Pagination,
  Account_Param,
  S_2_1_AccountService,
} from '../../../../core/services/2-security/s_2_1_account.service';
import { AccountSummary } from '../../../../core/models/2-security';
import { SelectOption } from '../../../../shared/ui/custom-select/custom-select.component';

@Component({
  selector: 'app-account-main',
  templateUrl: './2.1_account-main.component.html',
  styleUrl: './2.1_account-main.component.scss',
  standalone: false,
})
export class AccountMainComponent extends InjectBase implements OnInit, OnDestroy {
  readonly service = inject(S_2_1_AccountService);

  accounts: AccountSummary[] = [];
  loading = false;
  hasLoaded = false;
  errorMessage = '';

  pagination: Account_Pagination = {
    pageNumber: 1,
    pageSize: 10,
    totalCount: 0,
  };

  param: Account_Param = {
    searchKeyword: '',
    statusFilter: 'all',
  };

  // Getters/setters for template compatibility
  get searchKeyword(): string {return this.param.searchKeyword;}
  set searchKeyword(v: string) {this.param.searchKeyword = v;}

  get statusFilter(): string {return this.param.statusFilter;}
  set statusFilter(v: string) {this.param.statusFilter = v;}

  get isFiltered(): boolean {
    return !!this.param.searchKeyword?.trim() || (this.param.statusFilter !== 'all' && !!this.param.statusFilter);
  }

  get currentPage(): number {return this.pagination.pageNumber;}
  set currentPage(v: number) {this.pagination.pageNumber = v;}

  get pageSize(): number {return this.pagination.pageSize;}
  set pageSize(v: number) {this.pagination.pageSize = v;}

  get totalItems(): number {return this.filteredAccounts.length;}

  readonly statusOptions: SelectOption[] = [
    { value: 'all', label: 'common.all' },
    { value: 'active', label: 'common.active' },
    { value: 'inactive', label: 'common.inactive' },
  ];

  // Modal State
  selectedAccountId: number | null = null;
  modalMode: 'view' | 'edit' = 'view';
  isModalOpen = false;

  get filteredAccounts(): AccountSummary[] {
    const keyword = this.param.searchKeyword.trim().toLowerCase();
    return this.accounts.filter((account) => {
      const matchesKeyword =
        !keyword ||
        account.username.toLowerCase().includes(keyword) ||
        account.displayName.toLowerCase().includes(keyword);

      const matchesStatus =
        this.param.statusFilter === 'all' ||
        (this.param.statusFilter === 'active' && account.isActive) ||
        (this.param.statusFilter === 'inactive' && !account.isActive);

      return matchesKeyword && matchesStatus;
    });
  }

  get pagedAccounts(): AccountSummary[] {
    const start = (this.pagination.pageNumber - 1) * this.pagination.pageSize;
    return this.filteredAccounts.slice(start, start + this.pagination.pageSize);
  }

  ngOnInit(): void {
    this.getSource();
  }

  ngOnDestroy(): void {
    const source: Account_Memory = {
      pagination: this.pagination,
      param: this.param,
      selectedData: null,
      data: this.accounts,
    };
    this.service.setSource(source);
  }

  getSource(): void {
    const source = this.service.AccountSource();
    this.param = { ...source.param };
    this.pagination = { ...source.pagination };
    this.accounts = [...source.data];
    if (this.accounts.length > 0) {
      this.hasLoaded = true;
    }

    this.loadAccounts();
  }

  loadAccounts(): void {
    this.loading = true;
    this.errorMessage = '';
    this.service
      .getAccounts()
      .pipe(
        finalize(() => {
          this.loading = false;
          this.hasLoaded = true;
        }),
      )
      .subscribe({
        next: (data) => {
          this.accounts = data;
          this.pagination.totalCount = data.length;
        },
        error: (err: HttpErrorResponse) => {
          this.errorMessage = this.toast.handleHttpError(err, {}, 'common.errors.loadFailed');
        },
      });
  }

  applySearch(): void {
    this.pagination.pageNumber = 1;
  }

  resetFilter(): void {
    this.param.searchKeyword = '';
    this.param.statusFilter = 'all';
    this.pagination.pageNumber = 1;
  }

  changePage(page: number): void {
    this.pagination.pageNumber = page;
  }

  changePageSize(size: number): void {
    this.pagination.pageSize = size;
    this.pagination.pageNumber = 1;
  }

  openView(accountId: number): void {
    this.selectedAccountId = accountId;
    this.modalMode = 'view';
    this.isModalOpen = true;
  }

  openEdit(accountId: number): void {
    this.selectedAccountId = accountId;
    this.modalMode = 'edit';
    this.isModalOpen = true;
  }

  openAuthorize(accountId: number): void {
    void this.router.navigate(['/security/accounts', accountId, 'authorize']);
  }

  onAccountSaved(): void {
    this.loadAccounts();
  }

  navigateCreate(): void {
    void this.router.navigateByUrl('/security/accounts/new');
  }

  trackByAccountId(_index: number, account: AccountSummary): number {
    return account.appUserId;
  }

  trackByRoleName(_index: number, role: string): string {
    return role;
  }
}
