import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import {
  catchError,
  finalize,
  Observable,
  of,
  shareReplay,
  tap,
  throwError,
} from 'rxjs';

import { environment } from '../../../environments/environment';
import {
  AuthenticatedUser,
  LoginCredentials,
} from './authenticated-user.model';
import { AuthSessionStore } from './auth-session.store';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly session = inject(AuthSessionStore);
  private sessionRequest: Observable<AuthenticatedUser | null> | null = null;

  readonly currentUser = this.session.user;
  readonly isAuthenticated = this.session.isAuthenticated;

  login(credentials: LoginCredentials): Observable<AuthenticatedUser> {
    return this.http
      .post<AuthenticatedUser>(
        `${environment.apiBaseUrl}/auth/login`,
        credentials,
      )
      .pipe(tap((user) => this.session.setUser(user)));
  }

  logout(): Observable<void> {
    return this.http
      .post<void>(`${environment.apiBaseUrl}/auth/logout`, {})
      .pipe(finalize(() => this.session.clear()));
  }

  ensureSession(): Observable<AuthenticatedUser | null> {
    if (this.session.initialized()) {
      return of(this.session.user());
    }

    if (this.sessionRequest) {
      return this.sessionRequest;
    }

    this.sessionRequest = this.http
      .get<AuthenticatedUser>(`${environment.apiBaseUrl}/auth/me`)
      .pipe(
        tap((user) => this.session.setUser(user)),
        catchError((error: HttpErrorResponse) => {
          if (error.status === 401) {
            this.session.clear();
            return of(null);
          }

          return throwError(() => error);
        }),
        finalize(() => {
          this.sessionRequest = null;
        }),
        shareReplay({ bufferSize: 1, refCount: false }),
      );

    return this.sessionRequest;
  }
}
