import { computed, Injectable, signal } from '@angular/core';

import { AuthenticatedUser } from './authenticated-user.model';

@Injectable({ providedIn: 'root' })
export class AuthSessionStore {
  private readonly userState = signal<AuthenticatedUser | null>(null);
  private readonly initializedState = signal(false);

  readonly user = this.userState.asReadonly();
  readonly initialized = this.initializedState.asReadonly();
  readonly isAuthenticated = computed(() => this.userState() !== null);

  setUser(user: AuthenticatedUser): void {
    this.userState.set(user);
    this.initializedState.set(true);
  }

  clear(): void {
    this.userState.set(null);
    this.initializedState.set(true);
  }
}
