export interface AuditLog {
  id: string;
  userId: string | null;
  userEmail: string | null;
  action: string;
  entityName: string;
  entityId: string | null;
  oldValues: string | null;
  newValues: string | null;
  ipAddress: string | null;
  correlationId: string | null;
  httpMethod: string | null;
  requestPath: string | null;
  createdAtUtc: string;
}

export interface AuditFilters {
  entityName?: string;
  userId?: string;
  take?: number;
}