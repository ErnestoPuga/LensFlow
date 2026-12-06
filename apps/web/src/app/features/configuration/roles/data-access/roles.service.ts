import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environment';
import {
  CreateRoleRequest,
  RoleListItem,
  RolePermissions,
  UpdateRolePermissionsRequest,
} from '../models/role.models';

@Injectable({
  providedIn: 'root',
})
export class RolesService {
  private readonly http = inject(HttpClient);

  private readonly rolesUrl =
    `${environment.apiBaseUrl}/roles`;

  getRoles(): Observable<RoleListItem[]> {
    return this.http.get<RoleListItem[]>(
      this.rolesUrl,
    );
  }

  createRole(
    request: CreateRoleRequest,
  ): Observable<RoleListItem> {
    return this.http.post<RoleListItem>(
      this.rolesUrl,
      request,
    );
  }

  getRolePermissions(
    id: string,
  ): Observable<RolePermissions> {
    return this.http.get<RolePermissions>(
      `${this.rolesUrl}/${id}/permissions`,
    );
  }

  updateRolePermissions(
    id: string,
    request: UpdateRolePermissionsRequest,
  ): Observable<RolePermissions> {
    return this.http.put<RolePermissions>(
      `${this.rolesUrl}/${id}/permissions`,
      request,
    );
  }
}