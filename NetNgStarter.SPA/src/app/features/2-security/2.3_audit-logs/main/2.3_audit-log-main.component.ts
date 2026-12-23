import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { finalize } from 'rxjs';
import { AuditLogItem } from '../../../../core/models/2-security';
import {
  AuditLog_Memory,
  AuditLog_Pagination,
  AuditLog_Param,
  S_2_3_AuditLogService,
} from '../../../../core/services/2-security/s_2_3_audit-log.service';
import { InjectBase } from '../../../../core/utilities/inject-base';
import { SelectOption } from '../../../../shared/ui/custom-select/custom-select.component';

export interface AuditDiffRow {
  field: string;
  oldValue: string;
  newValue: string;
  isChanged: boolean;
}

@Component({
  selector: 'app-audit-log-main',
  templateUrl: './2.3_audit-log-main.component.html',
  styleUrl: './2.3_audit-log-main.component.scss',
  standalone: false,
})
export class AuditLogMainComponent extends InjectBase implements OnInit, OnDestroy {
  readonly service = inject(S_2_3_AuditLogService);

  logs: AuditLogItem[] = [];
  entityNames: string[] = [];
  loading = false;
  hasLoaded = false;
  errorMessage = '';

  selectedLog: AuditLogItem | null = null;
  diffRows: AuditDiffRow[] = [];
  isDetailOpen = false;

  pagination: AuditLog_Pagination = {
    pageNumber: 1,
    pageSize: 20,
    totalCount: 0,
  };

  param: AuditLog_Param = {
    keyword: '',
    entityName: 'all',
    action: 'all',
    fromDate: '',
    toDate: '',
  };

  readonly actionOptions: SelectOption[] = [
    { value: 'all', label: 'common.all' },
    { value: 'CREATE', label: 'security.auditLogs.actions.CREATE' },
    { value: 'UPDATE', label: 'security.auditLogs.actions.UPDATE' },
    { value: 'DELETE', label: 'security.auditLogs.actions.DELETE' },
  ];

  get entityOptions(): SelectOption[] {
    return [
      { value: 'all', label: 'common.all' },
      ...this.entityNames.map((name) => ({ value: name, label: name })),
    ];
  }

  get keyword(): string {
    return this.param.keyword;
  }
  set keyword(v: string) {
    this.param.keyword = v;
  }

  get entityName(): string {
    return this.param.entityName;
  }
  set entityName(v: string) {
    this.param.entityName = v || 'all';
  }

  get action(): string {
    return this.param.action;
  }
  set action(v: string) {
    this.param.action = v || 'all';
  }

  get fromDate(): string {
    return this.param.fromDate;
  }
  set fromDate(v: string) {
    this.param.fromDate = v || '';
  }

  get toDate(): string {
    return this.param.toDate;
  }
  set toDate(v: string) {
    this.param.toDate = v || '';
  }

  get isFiltered(): boolean {
    return (
      !!this.param.keyword?.trim() ||
      (this.param.entityName !== 'all' && !!this.param.entityName) ||
      (this.param.action !== 'all' && !!this.param.action) ||
      !!this.param.fromDate?.trim() ||
      !!this.param.toDate?.trim()
    );
  }

  ngOnInit(): void {
    const source = this.service.AuditLogSource();
    this.param = { ...source.param };
    this.pagination = { ...source.pagination };
    this.logs = [...source.data];
    this.entityNames = [...source.entityNames];
    if (this.logs.length > 0) {
      this.hasLoaded = true;
    }

    this.loadEntityNames();
    this.loadAuditLogs();
  }

  ngOnDestroy(): void {
    const source: AuditLog_Memory = {
      pagination: this.pagination,
      param: this.param,
      selectedData: this.selectedLog,
      data: this.logs,
      entityNames: this.entityNames,
    };
    this.service.setSource(source);
  }

  loadEntityNames(): void {
    this.service.getEntityNames().subscribe({
      next: (names) => {
        this.entityNames = names;
      },
      error: () => {
        // Non-critical for initial page render
      },
    });
  }

  loadAuditLogs(): void {
    this.loading = true;
    this.errorMessage = '';

    this.service
      .getAuditLogs({
        keyword: this.param.keyword,
        entityName: this.param.entityName,
        action: this.param.action,
        fromDate: this.param.fromDate,
        toDate: this.param.toDate,
        pageNumber: this.pagination.pageNumber,
        pageSize: this.pagination.pageSize,
      })
      .pipe(
        finalize(() => {
          this.loading = false;
          this.hasLoaded = true;
        }),
      )
      .subscribe({
        next: (paged) => {
          this.logs = paged.items;
          this.pagination = {
            pageNumber: paged.pageNumber,
            pageSize: paged.pageSize,
            totalCount: paged.totalCount,
          };
        },
        error: (error: HttpErrorResponse) => {
          this.errorMessage = this.toast.handleHttpError(error, {}, 'common.errors.loadFailed');
        },
      });
  }

  applySearch(): void {
    this.pagination.pageNumber = 1;
    this.loadAuditLogs();
  }

  resetFilter(): void {
    this.param = {
      keyword: '',
      entityName: 'all',
      action: 'all',
      fromDate: '',
      toDate: '',
    };
    this.pagination.pageNumber = 1;
    this.loadAuditLogs();
  }

  changePage(page: number): void {
    this.pagination.pageNumber = page;
    this.loadAuditLogs();
  }

  changePageSize(pageSize: number): void {
    this.pagination.pageSize = pageSize;
    this.pagination.pageNumber = 1;
    this.loadAuditLogs();
  }

  openDetail(item: AuditLogItem): void {
    this.selectedLog = item;
    this.diffRows = this.buildDiffRows(item);
    this.isDetailOpen = true;
  }

  closeDetail(): void {
    this.isDetailOpen = false;
    this.selectedLog = null;
    this.diffRows = [];
  }

  parseChangedColumns(item: AuditLogItem): string[] {
    if (!item.changedColumns) {
      return [];
    }
    try {
      const parsed = JSON.parse(item.changedColumns);
      return Array.isArray(parsed) ? parsed.map(String) : [];
    } catch {
      return [];
    }
  }

  actionBadgeClass(action: string): string {
    switch (action) {
      case 'CREATE':
        return 'status-active';
      case 'UPDATE':
        return 'status-info';
      case 'DELETE':
        return 'status-danger';
      default:
        return 'status-secondary';
    }
  }

  modalTone(action?: string): 'primary' | 'info' | 'warning' | 'danger' {
    switch (action) {
      case 'DELETE':
        return 'danger';
      case 'UPDATE':
        return 'info';
      default:
        return 'primary';
    }
  }

  formatLocalDateTime(isoUtc?: string | null): string {
    if (!isoUtc) {
      return '–';
    }
    const date = new Date(isoUtc);
    if (Number.isNaN(date.getTime())) {
      return isoUtc;
    }
    const locale = this.commonService.currentLanguage === 'en' ? 'en-US' : 'vi-VN';
    return new Intl.DateTimeFormat(locale, {
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
      hour: '2-digit',
      minute: '2-digit',
      second: '2-digit',
      hour12: false,
    }).format(date);
  }

  trackByAuditLogId(_index: number, item: AuditLogItem): number {
    return item.auditLogId;
  }

  private buildDiffRows(item: AuditLogItem): AuditDiffRow[] {
    const oldObj = this.parseJsonObject(item.oldValues);
    const newObj = this.parseJsonObject(item.newValues);
    const changedSet = new Set(this.parseChangedColumns(item));

    const keys = new Set<string>([
      ...Object.keys(oldObj),
      ...Object.keys(newObj),
    ]);

    return Array.from(keys).map((field) => {
      const hasOld = Object.prototype.hasOwnProperty.call(oldObj, field);
      const hasNew = Object.prototype.hasOwnProperty.call(newObj, field);
      const oldValue = hasOld ? this.formatDiffValue(oldObj[field]) : '–';
      const newValue = hasNew ? this.formatDiffValue(newObj[field]) : '–';
      const isChanged =
        changedSet.has(field) ||
        item.action === 'CREATE' ||
        item.action === 'DELETE' ||
        oldValue !== newValue;

      return { field, oldValue, newValue, isChanged };
    });
  }

  private parseJsonObject(json: string | null): Record<string, unknown> {
    if (!json) {
      return {};
    }
    try {
      const parsed = JSON.parse(json);
      return parsed && typeof parsed === 'object' && !Array.isArray(parsed)
        ? (parsed as Record<string, unknown>)
        : {};
    } catch {
      return {};
    }
  }

  private formatDiffValue(value: unknown): string {
    if (value === null || value === undefined) {
      return 'null';
    }
    if (typeof value === 'string') {
      return value;
    }
    if (typeof value === 'number' || typeof value === 'boolean') {
      return String(value);
    }
    return JSON.stringify(value);
  }
}
