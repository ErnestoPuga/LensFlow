import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  signal,
} from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';

import { AuthSessionStore } from '../../../../../core/auth/auth-session.store';
import { AppPermissions } from '../../../../../core/authorization/app-permissions';
import { UsersService } from '../../data-access/users.service';
import { UserListItem } from '../../models/user.models';

@Component({
  selector: 'lf-users-page',
  templateUrl: './users-page.component.html',
  styleUrl: './users-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UsersPageComponent {
  private readonly usersService = inject(UsersService);
  private readonly session = inject(AuthSessionStore);

  readonly users = signal<UserListItem[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  readonly canManage = computed(() =>
    this.session.user()?.permissions.includes(
      AppPermissions.users.manage,
    ) ?? false,
  );

  constructor() {
    this.loadUsers();
  }

  loadUsers(): void {
    this.loading.set(true);
    this.error.set(null);

    this.usersService.getUsers().subscribe({
      next: (users) => {
        this.users.set(users);
        this.loading.set(false);
      },
      error: (error: HttpErrorResponse) => {
        this.loading.set(false);

        if (error.status === 403) {
          this.error.set(
            'No tienes permiso para consultar usuarios.',
          );
          return;
        }

        this.error.set(
          'No fue posible cargar los usuarios.',
        );
      },
    });
  }

  fullName(user: UserListItem): string {
    return `${user.firstName} ${user.lastName}`.trim();
  }
}