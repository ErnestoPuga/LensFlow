import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environment';
import {
  CommercialCondition,
  CreateCommercialConditionRequest,
  UpdateCommercialConditionRequest,
  UpdateCommercialConditionStatusRequest,
} from '../models/commercial-condition.models';

@Injectable({
  providedIn: 'root',
})
export class CommercialConditionsService {
  private readonly http = inject(HttpClient);

  private readonly conditionsUrl =
    `${environment.apiBaseUrl}/commercial-conditions`;

  getConditions(): Observable<CommercialCondition[]> {
    return this.http.get<CommercialCondition[]>(
      this.conditionsUrl,
    );
  }

  getCondition(id: string): Observable<CommercialCondition> {
    return this.http.get<CommercialCondition>(
      `${this.conditionsUrl}/${id}`,
    );
  }

  createCondition(
    request: CreateCommercialConditionRequest,
  ): Observable<CommercialCondition> {
    return this.http.post<CommercialCondition>(
      this.conditionsUrl,
      request,
    );
  }

  updateCondition(
    id: string,
    request: UpdateCommercialConditionRequest,
  ): Observable<CommercialCondition> {
    return this.http.put<CommercialCondition>(
      `${this.conditionsUrl}/${id}`,
      request,
    );
  }

  updateStatus(
    id: string,
    request: UpdateCommercialConditionStatusRequest,
  ): Observable<CommercialCondition> {
    return this.http.patch<CommercialCondition>(
      `${this.conditionsUrl}/${id}/status`,
      request,
    );
  }
}