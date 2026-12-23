import { HttpClient } from '@angular/common/http';
import { Injectable, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { apiBaseUrl } from '../../api-config';
import {
  AccountDetail,
  AccountRole,
  AccountSummary,
  AuthorizeUserRequest,
  CreateAccountRequest,
  UpdateAccountRequest,
  UserAuthorizationData,
} from '../../models/2-security';
import { IClearCache } from '../cache.service';

export interface Account_Param {
  searchKeyword: string;
  statusFilter: string;
}

export interface Account_Pagination {
  pageNumber: number;
  pageSize: number;
  totalCount: number;
}

export interface Account_Memory {
  pagination: Account_Pagination;
  param: Account_Param;
  selectedData: AccountDetail | null;
  data: AccountSummary[];
}

@Injectable({
  providedIn: 'root',
})
export class S_2_1_AccountService implements IClearCache {
  readonly apiUrl = `${apiBaseUrl}/2.1/accounts`;

  initData: Account_Memory = <Account_Memory>{
    pagination: <Account_Pagination>{ pageNumber: 1, pageSize: 10, totalCount: 0 },
    param: <Account_Param>{ searchKeyword: '', statusFilter: 'all' },
    selectedData: null,
    data: [],
  };

  AccountSource = signal<Account_Memory>(structuredClone(this.initData));
  setSource = (source: Account_Memory) => this.AccountSource.set(source);

  constructor(private http: HttpClient) {}

  clearParams(): void {
    this.AccountSource.set(structuredClone(this.initData));
  }

  getAccounts(): Observable<AccountSummary[]> {
    return this.http.get<AccountSummary[]>(this.apiUrl).pipe(
      tap((data) => {
        this.AccountSource.update((src) => ({
          ...src,
          data,
          pagination: {
            ...src.pagination,
            totalCount: data.length,
          },
        }));
      }),
    );
  }

  getAccountById(appUserId: number): Observable<AccountDetail> {
    return this.http.get<AccountDetail>(`${this.apiUrl}/${appUserId}`);
  }

  getAssignableRoles(): Observable<AccountRole[]> {
    return this.http.get<AccountRole[]>(`${this.apiUrl}/roles`);
  }

  createAccount(request: CreateAccountRequest): Observable<AccountSummary> {
    return this.http.post<AccountSummary>(this.apiUrl, request).pipe(
      tap((created) => {
        this.AccountSource.update((src) => ({
          ...src,
          data: [created, ...src.data],
          pagination: {
            ...src.pagination,
            totalCount: src.pagination.totalCount + 1,
          },
        }));
      }),
    );
  }

  updateAccount(appUserId: number, request: UpdateAccountRequest): Observable<AccountSummary> {
    return this.http.put<AccountSummary>(`${this.apiUrl}/${appUserId}`, request).pipe(
      tap((updated) => {
        this.AccountSource.update((src) => ({
          ...src,
          data: src.data.map((item) => (item.appUserId === appUserId ? updated : item)),
        }));
      }),
    );
  }

  getUserAuthorizations(appUserId: number): Observable<UserAuthorizationData> {
    return this.http.get<UserAuthorizationData>(`${this.apiUrl}/${appUserId}/authorizations`);
  }

  saveUserAuthorizations(appUserId: number, request: AuthorizeUserRequest): Observable<{ success: boolean; message: string }> {
    return this.http.post<{ success: boolean; message: string }>(`${this.apiUrl}/${appUserId}/authorizations`, request);
  }
}
