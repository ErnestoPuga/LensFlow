import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environment';
import {
  CreateCustomerRequest,
  Customer,
  UpdateCustomerRequest,
  UpdateCustomerStatusRequest,
} from '../models/customer.models';

@Injectable({
  providedIn: 'root',
})
export class CustomersService {
  private readonly http = inject(HttpClient);

  private readonly customersUrl =
    `${environment.apiBaseUrl}/customers`;

  getCustomers(): Observable<Customer[]> {
    return this.http.get<Customer[]>(
      this.customersUrl,
    );
  }

  getCustomer(id: string): Observable<Customer> {
    return this.http.get<Customer>(
      `${this.customersUrl}/${id}`,
    );
  }

  createCustomer(
    request: CreateCustomerRequest,
  ): Observable<Customer> {
    return this.http.post<Customer>(
      this.customersUrl,
      request,
    );
  }

  updateCustomer(
    id: string,
    request: UpdateCustomerRequest,
  ): Observable<Customer> {
    return this.http.put<Customer>(
      `${this.customersUrl}/${id}`,
      request,
    );
  }

  updateCustomerStatus(
    id: string,
    request: UpdateCustomerStatusRequest,
  ): Observable<Customer> {
    return this.http.patch<Customer>(
      `${this.customersUrl}/${id}/status`,
      request,
    );
  }
}