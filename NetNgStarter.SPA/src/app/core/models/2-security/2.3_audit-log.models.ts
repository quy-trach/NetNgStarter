export type AuditActionType = 'CREATE' | 'UPDATE' | 'DELETE';

export interface AuditLogItem {
  auditLogId: number;
  actorUserId: number | null;
  actorUsername: string | null;
  action: AuditActionType | string;
  entityName: string;
  entityId: string;
  oldValues: string | null;
  newValues: string | null;
  changedColumns: string | null;
  ipAddress: string | null;
  traceId: string | null;
  createdAtUtc: string;
}

export interface AuditLogQueryRequest {
  keyword?: string;
  entityName?: string;
  action?: string;
  fromDate?: string;
  toDate?: string;
  pageNumber?: number;
  pageSize?: number;
}
