import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environment';

import {
  CreateUserRequest,
  RoleListItem,
  UpdateUserRequest,
  UpdateUserRolesRequest,
  UpdateUserStatusRequest,
  UserDetails,
  UserListItem,
  UserRoles,
} from '../models/user.models';

@Injectable({
  providedIn: 'root',
})
export class UsersService {
  private readonly http = inject(HttpClient);

  private readonly usersUrl =
    `${environment.apiBaseUrl}/users`;

  private readonly rolesUrl =
    `${environment.apiBaseUrl}/roles`;

  getUsers(): Observable<UserListItem[]> {
    return this.http.get<UserListItem[]>(
      this.usersUrl,
    );
  }

  getUser(id: string): Observable<UserDetails> {
    return this.http.get<UserDetails>(
      `${this.usersUrl}/${id}`,
    );
  }

  createUser(
    request: CreateUserRequest,
  ): Observable<UserDetails> {
    return this.http.post<UserDetails>(
      this.usersUrl,
      request,
    );
  }

  updateUser(
    id: string,
    request: UpdateUserRequest,
  ): Observable<UserDetails> {
    return this.http.put<UserDetails>(
      `${this.usersUrl}/${id}`,
      request,
    );
  }

  updateUserStatus(
    id: string,
    request: UpdateUserStatusRequest,
  ): Observable<UserDetails> {
    return this.http.patch<UserDetails>(
      `${this.usersUrl}/${id}/status`,
      request,
    );
  }

  getUserRoles(
    id: string,
  ): Observable<UserRoles> {
    return this.http.get<UserRoles>(
      `${this.usersUrl}/${id}/roles`,
    );
  }

  updateUserRoles(
    id: string,
    request: UpdateUserRolesRequest,
  ): Observable<UserRoles> {
    return this.http.put<UserRoles>(
      `${this.usersUrl}/${id}/roles`,
      request,
    );
  }

  getRoles(): Observable<RoleListItem[]> {
    return this.http.get<RoleListItem[]>(
      this.rolesUrl,
    );
  }
}