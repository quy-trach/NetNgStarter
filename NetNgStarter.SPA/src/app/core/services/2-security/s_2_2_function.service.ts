import { HttpClient } from '@angular/common/http';
import { Injectable, signal } from '@angular/core';
import { Observable, Subject, tap } from 'rxjs';
import { apiBaseUrl } from '../../api-config';
import {
  FunctionCatalogItem,
  FunctionWriteRequest,
} from '../../models/2-security';
import { IClearCache } from '../cache.service';

export interface Function_Param {
  searchKeyword: string;
  statusFilter: string;
  typeFilter: string;
}

export interface Function_Pagination {
  pageNumber: number;
  pageSize: number;
  totalCount: number;
}

export interface Function_Memory {
  pagination: Function_Pagination;
  param: Function_Param;
  selectedData: FunctionCatalogItem | null;
  data: FunctionCatalogItem[];
}

@Injectable({
  providedIn: 'root',
})
export class S_2_2_FunctionService implements IClearCache {
  readonly apiUrl = `${apiBaseUrl}/2.2/functions`;
  private readonly navigationRefresh = new Subject<void>();
  readonly navigationRefresh$ = this.navigationRefresh.asObservable();

  initData: Function_Memory = <Function_Memory>{
    pagination: <Function_Pagination>{ pageNumber: 1, pageSize: 10, totalCount: 0 },
    param: <Function_Param>{ searchKeyword: '', statusFilter: 'all', typeFilter: 'all' },
    selectedData: null,
    data: [],
  };

  FunctionSource = signal<Function_Memory>(structuredClone(this.initData));
  setSource = (source: Function_Memory) => this.FunctionSource.set(source);

  constructor(private http: HttpClient) {}

  clearParams(): void {
    this.FunctionSource.set(structuredClone(this.initData));
  }

  refreshNavigation(): void {
    this.navigationRefresh.next();
  }

  getFunctions(): Observable<FunctionCatalogItem[]> {
    return this.http.get<FunctionCatalogItem[]>(this.apiUrl).pipe(
      tap((data) => {
        this.FunctionSource.update((src) => ({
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

  getNavigation(): Observable<FunctionCatalogItem[]> {
    return this.http.get<FunctionCatalogItem[]>(`${this.apiUrl}/navigation`);
  }

  createFunction(request: FunctionWriteRequest): Observable<FunctionCatalogItem> {
    return this.http.post<FunctionCatalogItem>(this.apiUrl, request).pipe(
      tap((created) => {
        this.FunctionSource.update((src) => ({
          ...src,
          data: [...src.data, created],
          pagination: {
            ...src.pagination,
            totalCount: src.pagination.totalCount + 1,
          },
        }));
        this.refreshNavigation();
      }),
    );
  }

  updateFunction(functionId: number, request: FunctionWriteRequest): Observable<FunctionCatalogItem> {
    return this.http.put<FunctionCatalogItem>(`${this.apiUrl}/${functionId}`, request).pipe(
      tap((updated) => {
        this.FunctionSource.update((src) => ({
          ...src,
          data: src.data.map((item) => (item.functionId === functionId ? updated : item)),
        }));
        this.refreshNavigation();
      }),
    );
  }

  deactivateFunction(functionId: number): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${functionId}`).pipe(
      tap(() => {
        this.FunctionSource.update((src) => ({
          ...src,
          data: src.data.map((item) =>
            item.functionId === functionId ? { ...item, isActive: false } : item,
          ),
        }));
        this.refreshNavigation();
      }),
    );
  }
}
