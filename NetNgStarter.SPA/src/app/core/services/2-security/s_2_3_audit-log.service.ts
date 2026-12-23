import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { apiBaseUrl } from '../../api-config';
import { AuditLogItem, AuditLogQueryRequest } from '../../models/2-security';
import { PagedResult } from '../../models/common/pagination.models';
import { IClearCache } from '../cache.service';

export interface AuditLog_Param {
  keyword: string;
  entityName: string;
  action: string;
  fromDate: string;
  toDate: string;
}

export interface AuditLog_Pagination {
  pageNumber: number;
  pageSize: number;
  totalCount: number;
}

export interface AuditLog_Memory {
  pagination: AuditLog_Pagination;
  param: AuditLog_Param;
  selectedData: AuditLogItem | null;
  data: AuditLogItem[];
  entityNames: string[];
}

@Injectable({
  providedIn: 'root',
})
export class S_2_3_AuditLogService implements IClearCache {
  readonly apiUrl = `${apiBaseUrl}/2.3/audit-logs`;

  initData: AuditLog_Memory = <AuditLog_Memory>{
    pagination: <AuditLog_Pagination>{ pageNumber: 1, pageSize: 20, totalCount: 0 },
    param: <AuditLog_Param>{
      keyword: '',
      entityName: 'all',
      action: 'all',
      fromDate: '',
      toDate: '',
    },
    selectedData: null,
    data: [],
    entityNames: [],
  };

  AuditLogSource = signal<AuditLog_Memory>(structuredClone(this.initData));
  setSource = (source: AuditLog_Memory) => this.AuditLogSource.set(source);

  constructor(private readonly http: HttpClient) {}

  clearParams(): void {
    this.AuditLogSource.set(structuredClone(this.initData));
  }

  getAuditLogs(request: AuditLogQueryRequest): Observable<PagedResult<AuditLogItem>> {
    let params = new HttpParams()
      .set('pageNumber', String(request.pageNumber ?? 1))
      .set('pageSize', String(request.pageSize ?? 20));

    if (request.keyword?.trim()) {
      params = params.set('keyword', request.keyword.trim());
    }
    if (request.entityName && request.entityName !== 'all') {
      params = params.set('entityName', request.entityName);
    }
    if (request.action && request.action !== 'all') {
      params = params.set('action', request.action);
    }
    if (request.fromDate?.trim()) {
      params = params.set('fromDate', request.fromDate.trim());
    }
    if (request.toDate?.trim()) {
      params = params.set('toDate', request.toDate.trim());
    }

    return this.http.get<PagedResult<AuditLogItem>>(this.apiUrl, { params }).pipe(
      tap((paged) => {
        this.AuditLogSource.update((src) => ({
          ...src,
          data: paged.items,
          pagination: {
            pageNumber: paged.pageNumber,
            pageSize: paged.pageSize,
            totalCount: paged.totalCount,
          },
        }));
      }),
    );
  }

  getEntityNames(): Observable<string[]> {
    return this.http.get<string[]>(`${this.apiUrl}/entities`).pipe(
      tap((entityNames) => {
        this.AuditLogSource.update((src) => ({
          ...src,
          entityNames,
        }));
      }),
    );
  }
}
