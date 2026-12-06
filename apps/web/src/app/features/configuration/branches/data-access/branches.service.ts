import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environment';
import {
  Branch,
  CreateBranchRequest,
  UpdateBranchRequest,
  UpdateBranchStatusRequest,
} from '../models/branch.models';

@Injectable({
  providedIn: 'root',
})
export class BranchesService {
  private readonly http = inject(HttpClient);

  private readonly branchesUrl =
    `${environment.apiBaseUrl}/branches`;

  getBranches(): Observable<Branch[]> {
    return this.http.get<Branch[]>(
      this.branchesUrl,
    );
  }

  getBranch(id: string): Observable<Branch> {
    return this.http.get<Branch>(
      `${this.branchesUrl}/${id}`,
    );
  }

  createBranch(
    request: CreateBranchRequest,
  ): Observable<Branch> {
    return this.http.post<Branch>(
      this.branchesUrl,
      request,
    );
  }

  updateBranch(
    id: string,
    request: UpdateBranchRequest,
  ): Observable<Branch> {
    return this.http.put<Branch>(
      `${this.branchesUrl}/${id}`,
      request,
    );
  }

  updateBranchStatus(
    id: string,
    request: UpdateBranchStatusRequest,
  ): Observable<Branch> {
    return this.http.patch<Branch>(
      `${this.branchesUrl}/${id}/status`,
      request,
    );
  }
}