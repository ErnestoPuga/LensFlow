import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environment';
import {
  CreateWarehouseRequest,
  UpdateWarehouseRequest,
  UpdateWarehouseStatusRequest,
  Warehouse,
} from '../models/warehouse.models';

@Injectable({
  providedIn: 'root',
})
export class WarehousesService {
  private readonly http = inject(HttpClient);

  private readonly warehousesUrl =
    `${environment.apiBaseUrl}/warehouses`;

  getWarehouses(): Observable<Warehouse[]> {
    return this.http.get<Warehouse[]>(
      this.warehousesUrl,
    );
  }

  getWarehouse(id: string): Observable<Warehouse> {
    return this.http.get<Warehouse>(
      `${this.warehousesUrl}/${id}`,
    );
  }

  createWarehouse(
    request: CreateWarehouseRequest,
  ): Observable<Warehouse> {
    return this.http.post<Warehouse>(
      this.warehousesUrl,
      request,
    );
  }

  updateWarehouse(
    id: string,
    request: UpdateWarehouseRequest,
  ): Observable<Warehouse> {
    return this.http.put<Warehouse>(
      `${this.warehousesUrl}/${id}`,
      request,
    );
  }

  updateWarehouseStatus(
    id: string,
    request: UpdateWarehouseStatusRequest,
  ): Observable<Warehouse> {
    return this.http.patch<Warehouse>(
      `${this.warehousesUrl}/${id}/status`,
      request,
    );
  }
}