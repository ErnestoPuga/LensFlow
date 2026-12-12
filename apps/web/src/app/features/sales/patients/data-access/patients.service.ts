import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environment';
import {
  CreatePatientRequest,
  Patient,
  UpdatePatientRequest,
  UpdatePatientStatusRequest,
} from '../models/patient.models';

@Injectable({
  providedIn: 'root',
})
export class PatientsService {
  private readonly http = inject(HttpClient);

  private readonly patientsUrl =
    `${environment.apiBaseUrl}/patients`;

  getPatients(): Observable<Patient[]> {
    return this.http.get<Patient[]>(
      this.patientsUrl,
    );
  }

  getPatient(id: string): Observable<Patient> {
    return this.http.get<Patient>(
      `${this.patientsUrl}/${id}`,
    );
  }

  createPatient(
    request: CreatePatientRequest,
  ): Observable<Patient> {
    return this.http.post<Patient>(
      this.patientsUrl,
      request,
    );
  }

  updatePatient(
    id: string,
    request: UpdatePatientRequest,
  ): Observable<Patient> {
    return this.http.put<Patient>(
      `${this.patientsUrl}/${id}`,
      request,
    );
  }

  updatePatientStatus(
    id: string,
    request: UpdatePatientStatusRequest,
  ): Observable<Patient> {
    return this.http.patch<Patient>(
      `${this.patientsUrl}/${id}/status`,
      request,
    );
  }
}