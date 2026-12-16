import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environment';

import {
  CreateQuotationRequest,
  Quotation,
  QuotationStatus,
  UpdateQuotationRequest,
} from '../models/quotation.models';

@Injectable({
  providedIn: 'root',
})
export class QuotationsService {
  private readonly http = inject(HttpClient);

  private readonly baseUrl =
    `${environment.apiBaseUrl}/quotations`;

  getAll(): Observable<Quotation[]> {
    return this.http.get<Quotation[]>(
      this.baseUrl,
    );
  }

  getById(
    id: string,
  ): Observable<Quotation> {
    return this.http.get<Quotation>(
      `${this.baseUrl}/${id}`,
    );
  }

  create(
    request: CreateQuotationRequest,
  ): Observable<Quotation> {
    return this.http.post<Quotation>(
      this.baseUrl,
      request,
    );
  }

  update(
    id: string,
    request: UpdateQuotationRequest,
  ): Observable<Quotation> {
    return this.http.put<Quotation>(
      `${this.baseUrl}/${id}`,
      request,
    );
  }

  updateStatus(
    id: string,
    status: QuotationStatus,
  ): Observable<Quotation> {
    return this.http.patch<Quotation>(
      `${this.baseUrl}/${id}/status`,
      {
        status,
      },
    );
  }
}