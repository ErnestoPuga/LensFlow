import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environment';
import {
  AuditFilters,
  AuditLog,
} from '../models/audit.models';

@Injectable({
  providedIn: 'root',
})
export class AuditService {
  private readonly http = inject(HttpClient);

  private readonly auditUrl =
    `${environment.apiBaseUrl}/audit`;

  getAuditLogs(
    filters: AuditFilters = {},
  ): Observable<AuditLog[]> {
    let params = new HttpParams();

    if (filters.entityName) {
      params = params.set(
        'entityName',
        filters.entityName,
      );
    }

    if (filters.userId) {
      params = params.set(
        'userId',
        filters.userId,
      );
    }

    if (filters.take) {
      params = params.set(
        'take',
        filters.take,
      );
    }

    return this.http.get<AuditLog[]>(
      this.auditUrl,
      { params },
    );
  }
}