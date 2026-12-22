import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environment';
import {
  SalesHistoryDetail,
  SalesHistoryEntry,
  SalesHistoryFilters,
} from '../models/sales-history.models';

@Injectable({ providedIn: 'root' })
export class SalesHistoryService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl =
    `${environment.apiBaseUrl}/sales-history`;

  getHistory(
    filters: SalesHistoryFilters,
  ): Observable<SalesHistoryEntry[]> {
    let params = new HttpParams();

    for (const [key, value] of Object.entries(filters)) {
      if (value) {
        params = params.set(key, value);
      }
    }

    return this.http.get<SalesHistoryEntry[]>(
      this.baseUrl,
      { params },
    );
  }

  getById(orderId: string): Observable<SalesHistoryDetail> {
    return this.http.get<SalesHistoryDetail>(
      `${this.baseUrl}/${orderId}`,
    );
  }
}
