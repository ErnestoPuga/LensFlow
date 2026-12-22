import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environment';
import {
  CreateDirectSaleRequest,
  Order,
  OrderStatus,
  UpdateOrderStatusRequest,
} from '../models/order.models';

@Injectable({ providedIn: 'root' })
export class OrdersService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl =
    `${environment.apiBaseUrl}/orders`;

  getAll(): Observable<Order[]> {
    return this.http.get<Order[]>(this.baseUrl);
  }

  getById(id: string): Observable<Order> {
    return this.http.get<Order>(
      `${this.baseUrl}/${id}`,
    );
  }

  createFromQuotation(
    quotationId: string,
  ): Observable<Order> {
    return this.http.post<Order>(
      `${this.baseUrl}/from-quotation/${quotationId}`,
      null,
    );
  }

  createDirectSale(
    request: CreateDirectSaleRequest,
  ): Observable<Order> {
    return this.http.post<Order>(
      `${this.baseUrl}/direct-sale`,
      request,
    );
  }

  updateStatus(
    id: string,
    status: OrderStatus,
  ): Observable<Order> {
    const request: UpdateOrderStatusRequest = { status };

    return this.http.patch<Order>(
      `${this.baseUrl}/${id}/status`,
      request,
    );
  }
}
