import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  signal,
} from '@angular/core';
import {
  FormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';

import { AuthSessionStore } from '../../../../../core/auth/auth-session.store';
import { AppPermissions } from '../../../../../core/authorization/app-permissions';
import { UsersService } from '../../data-access/users.service';
import {
  RoleListItem,
  UserDetails,
  UserListItem,
} from '../../models/user.models';

@Component({
  selector: 'lf-users-page',
  imports: [ReactiveFormsModule],
  templateUrl: './users-page.component.html',
  styleUrl: './users-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UsersPageComponent {
  private readonly usersService = inject(UsersService);
  private readonly session = inject(AuthSessionStore);
  private readonly formBuilder = inject(FormBuilder);

  readonly users = signal<UserListItem[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  readonly createModalOpen = signal(false);
  readonly creating = signal(false);
  readonly createError = signal<string | null>(null);
  readonly createSuccess = signal<string | null>(null);
  readonly showPassword = signal(false);

  readonly editModalOpen = signal(false);
  readonly editing = signal(false);
  readonly editError = signal<string | null>(null);
  readonly selectedUser = signal<UserListItem | null>(null);

  readonly statusModalOpen = signal(false);
  readonly statusUpdating = signal(false);
  readonly statusError = signal<string | null>(null);
  readonly statusUser = signal<UserListItem | null>(null);

  readonly currentUserId = computed(
  () => this.session.user()?.id ?? null,
);

  readonly canManage = computed(
    () =>
      this.session
        .user()
        ?.permissions.includes(AppPermissions.users.manage) ?? false,
  );

  readonly canViewRoles = computed(() => {
    const permissions =
      this.session.user()?.permissions ?? [];

    return permissions.includes(
      AppPermissions.roles.view,
    );
  });

  readonly canManageRoles = computed(() => {
    const permissions =
      this.session.user()?.permissions ?? [];

    return (
      permissions.includes(
        AppPermissions.users.manage,
      ) &&
      permissions.includes(
        AppPermissions.roles.view,
      ) &&
      permissions.includes(
        AppPermissions.roles.manage,
      )
    );
  });

  readonly createForm = this.formBuilder.nonNullable.group({
    firstName: [
      '',
      [
        Validators.required,
        Validators.maxLength(100),
      ],
    ],
    lastName: [
      '',
      [
        Validators.required,
        Validators.maxLength(100),
      ],
    ],
    email: [
      '',
      [
        Validators.required,
        Validators.email,
      ],
    ],
    password: [
      '',
      [
        Validators.required,
        Validators.minLength(10),
        Validators.pattern(/[A-Z]/),
        Validators.pattern(/[a-z]/),
        Validators.pattern(/[0-9]/),
        Validators.pattern(/[^A-Za-z0-9]/),
      ],
    ],
  });

  readonly editForm = this.formBuilder.nonNullable.group({
    firstName: [
      '',
      [
        Validators.required,
        Validators.maxLength(100),
      ],
    ],
    lastName: [
      '',
      [
        Validators.required,
        Validators.maxLength(100),
      ],
    ],
    email: [
      '',
      [
        Validators.required,
        Validators.email,
      ],
    ],
  });

  readonly detailModalOpen = signal(false);
readonly detailLoading = signal(false);
readonly detailError = signal<string | null>(null);

readonly selectedUserDetails =
  signal<UserDetails | null>(null);

readonly availableRoles =
  signal<RoleListItem[]>([]);

readonly selectedRoleIds =
  signal<string[]>([]);

readonly savingRoles = signal(false);
readonly rolesError = signal<string | null>(null);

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

  openCreateModal(): void {
    if (!this.canManage()) {
      return;
    }

    this.createError.set(null);
    this.createSuccess.set(null);
    this.showPassword.set(false);
    this.createForm.reset();

    this.createModalOpen.set(true);
  }

  closeCreateModal(): void {
    if (this.creating()) {
      return;
    }

    this.createModalOpen.set(false);
    this.createError.set(null);
    this.showPassword.set(false);
    this.createForm.reset();
  }

  togglePassword(): void {
    this.showPassword.update((value) => !value);
  }

  createUser(): void {
    if (!this.canManage()) {
      return;
    }

    if (this.createForm.invalid) {
      this.createForm.markAllAsTouched();
      return;
    }

    this.creating.set(true);
    this.createError.set(null);
    this.createSuccess.set(null);

    const formValue = this.createForm.getRawValue();

    this.usersService
      .createUser({
        firstName: formValue.firstName.trim(),
        lastName: formValue.lastName.trim(),
        email: formValue.email.trim(),
        password: formValue.password,
      })
      .subscribe({
        next: (user) => {
          this.creating.set(false);
          this.createModalOpen.set(false);
          this.createForm.reset();
          this.showPassword.set(false);

          this.createSuccess.set(
            `El usuario ${user.firstName} ${user.lastName} fue creado correctamente.`,
          );

          this.loadUsers();
        },
        error: (error: HttpErrorResponse) => {
          this.creating.set(false);

          if (error.status === 409) {
            this.createError.set(
              'Ya existe un usuario registrado con ese correo electrónico.',
            );
            return;
          }

          if (error.status === 400) {
            this.createError.set(
              'Revisa la información capturada. La contraseña debe cumplir con los requisitos de seguridad.',
            );
            return;
          }

          if (error.status === 403) {
            this.createError.set(
              'No tienes permiso para crear usuarios.',
            );
            return;
          }

          this.createError.set(
            'No fue posible crear el usuario.',
          );
        },
      });
  }

  openEditModal(user: UserListItem): void {
    if (!this.canManage()) {
      return;
    }

    this.selectedUser.set(user);
    this.editError.set(null);

    this.editForm.setValue({
      firstName: user.firstName,
      lastName: user.lastName,
      email: user.email,
    });

    this.editModalOpen.set(true);
  }

  closeEditModal(): void {
    if (this.editing()) {
      return;
    }

    this.editModalOpen.set(false);
    this.selectedUser.set(null);
    this.editError.set(null);
    this.editForm.reset();
  }

  updateUser(): void {
    const user = this.selectedUser();

    if (
      !user ||
      !this.canManage()
    ) {
      return;
    }

    if (this.editForm.invalid) {
      this.editForm.markAllAsTouched();
      return;
    }

    this.editing.set(true);
    this.editError.set(null);
    this.createSuccess.set(null);

    const formValue = this.editForm.getRawValue();

    this.usersService
      .updateUser(user.id, {
        firstName: formValue.firstName.trim(),
        lastName: formValue.lastName.trim(),
        email: formValue.email.trim(),
      })
      .subscribe({
        next: (updatedUser) => {
          this.editing.set(false);
          this.editModalOpen.set(false);
          this.selectedUser.set(null);
          this.editForm.reset();

          this.createSuccess.set(
            `El usuario ${updatedUser.firstName} ${updatedUser.lastName} fue actualizado correctamente.`,
          );

          this.loadUsers();
        },

        error: (error: HttpErrorResponse) => {
          this.editing.set(false);

          if (error.status === 409) {
            this.editError.set(
              'Ya existe otro usuario registrado con ese correo electrónico.',
            );
            return;
          }

          if (error.status === 400) {
            this.editError.set(
              'Revisa la información capturada.',
            );
            return;
          }

          if (error.status === 403) {
            this.editError.set(
              'No tienes permiso para editar usuarios.',
            );
            return;
          }

          if (error.status === 404) {
            this.editError.set(
              'El usuario ya no existe.',
            );
            return;
          }

          this.editError.set(
            'No fue posible actualizar el usuario.',
          );
        },
      });
  }

  openStatusModal(user: UserListItem): void {
    if (!this.canManage()) {
      return;
    }

    if (user.id === this.currentUserId()) {
      return;
    }

    this.statusUser.set(user);
    this.statusError.set(null);
    this.statusModalOpen.set(true);
  }

  closeStatusModal(): void {
    if (this.statusUpdating()) {
      return;
    }

    this.statusModalOpen.set(false);
    this.statusUser.set(null);
    this.statusError.set(null);
  }

  updateUserStatus(): void {
    const user = this.statusUser();

    if (!user || !this.canManage()) {
      return;
    }

    const newStatus = !user.isActive;

    this.statusUpdating.set(true);
    this.statusError.set(null);
    this.createSuccess.set(null);

    this.usersService
      .updateUserStatus(user.id, {
        isActive: newStatus,
      })
      .subscribe({
        next: (updatedUser) => {
          this.statusUpdating.set(false);
          this.statusModalOpen.set(false);
          this.statusUser.set(null);

          this.createSuccess.set(
            newStatus
              ? `El usuario ${updatedUser.firstName} ${updatedUser.lastName} fue activado correctamente.`
              : `El usuario ${updatedUser.firstName} ${updatedUser.lastName} fue desactivado correctamente.`,
          );

          this.loadUsers();
        },

        error: (error: HttpErrorResponse) => {
          this.statusUpdating.set(false);

          if (error.status === 403) {
            this.statusError.set(
              'No tienes permiso para cambiar el estado de usuarios.',
            );
            return;
          }

          if (error.status === 404) {
            this.statusError.set(
              'El usuario ya no existe.',
            );
            return;
          }

          this.statusError.set(
            'No fue posible actualizar el estado del usuario.',
          );
        },
      });
  }

  openDetailModal(user: UserListItem): void {
    this.detailModalOpen.set(true);
    this.detailLoading.set(true);
    this.detailError.set(null);
    this.rolesError.set(null);

    this.selectedUserDetails.set(null);
    this.availableRoles.set([]);
    this.selectedRoleIds.set([]);

    this.usersService.getUser(user.id).subscribe({
      next: (details) => {
        this.selectedUserDetails.set(details);

        if (!this.canManageRoles()) {
          this.detailLoading.set(false);
          return;
        }

        this.loadRoleManagement(details.id);
      },

      error: (error: HttpErrorResponse) => {
        this.detailLoading.set(false);

        if (error.status === 404) {
          this.detailError.set(
            'El usuario ya no existe.',
          );
          return;
        }

        if (error.status === 403) {
          this.detailError.set(
            'No tienes permiso para consultar este usuario.',
          );
          return;
        }

        this.detailError.set(
          'No fue posible cargar el detalle del usuario.',
        );
      },
    });
  }

  private loadRoleManagement(userId: string): void {
    let assignedCompleted = false;
    let availableCompleted = false;

    const finishLoading = (): void => {
      if (
        assignedCompleted &&
        availableCompleted
      ) {
        this.detailLoading.set(false);
      }
    };

    this.usersService
      .getUserRoles(userId)
      .subscribe({
        next: (response) => {
          this.selectedRoleIds.set(
            response.roles.map((role) => role.id),
          );

          assignedCompleted = true;
          finishLoading();
        },

        error: () => {
          assignedCompleted = true;
          this.rolesError.set(
            'No fue posible consultar los roles asignados.',
          );
          finishLoading();
        },
      });

    this.usersService.getRoles().subscribe({
      next: (roles) => {
        this.availableRoles.set(roles);

        availableCompleted = true;
        finishLoading();
      },

      error: () => {
        availableCompleted = true;
        this.rolesError.set(
          'No fue posible consultar los roles disponibles.',
        );
        finishLoading();
      },
    });
  }

  closeDetailModal(): void {
    if (this.savingRoles()) {
      return;
    }

    this.detailModalOpen.set(false);
    this.detailLoading.set(false);
    this.detailError.set(null);
    this.rolesError.set(null);
    this.selectedUserDetails.set(null);
    this.availableRoles.set([]);
    this.selectedRoleIds.set([]);
  }

  isRoleSelected(roleId: string): boolean {
    return this.selectedRoleIds()
      .includes(roleId);
  }

  toggleRole(roleId: string): void {
    if (!this.canManageRoles()) {
      return;
    }

    const current =
      this.selectedRoleIds();

    if (current.includes(roleId)) {
      this.selectedRoleIds.set(
        current.filter(
          (id) => id !== roleId,
        ),
      );

      return;
    }

    this.selectedRoleIds.set([
      ...current,
      roleId,
    ]);
  }

  saveRoles(): void {
    const user =
      this.selectedUserDetails();

    if (
      !user ||
      !this.canManageRoles()
    ) {
      return;
    }

    this.savingRoles.set(true);
    this.rolesError.set(null);
    this.createSuccess.set(null);

    this.usersService
      .updateUserRoles(user.id, {
        roleIds: this.selectedRoleIds(),
      })
      .subscribe({
        next: (response) => {
          this.savingRoles.set(false);

          this.selectedRoleIds.set(
            response.roles.map(
              (role) => role.id,
            ),
          );

          this.selectedUserDetails.update(
            (details) =>
              details
                ? {
                    ...details,
                    roles:
                      response.roles.map(
                        (role) => role.name,
                      ),
                  }
                : details,
          );

          this.createSuccess.set(
            `Los roles de ${user.firstName} ${user.lastName} fueron actualizados correctamente.`,
          );

          this.closeDetailModal();
        },

        error: (error: HttpErrorResponse) => {
          this.savingRoles.set(false);

          if (error.status === 409) {
            this.rolesError.set(
              'No es posible aplicar este cambio. LensFlow protege el último usuario Administrator.',
            );
            return;
          }

          if (error.status === 400) {
            this.rolesError.set(
              'Uno o más roles seleccionados ya no existen.',
            );
            return;
          }

          if (error.status === 403) {
            this.rolesError.set(
              'No tienes permiso para modificar roles.',
            );
            return;
          }

          if (error.status === 404) {
            this.rolesError.set(
              'El usuario ya no existe.',
            );
            return;
          }

          this.rolesError.set(
            'No fue posible actualizar los roles.',
          );
        },
      });
  }

  fullName(user: UserListItem): string {
    return `${user.firstName} ${user.lastName}`.trim();
  }

  formatDate(value: string): string {
    const date = new Date(value);

    return new Intl.DateTimeFormat(
      'es-MX',
      {
        dateStyle: 'medium',
        timeStyle: 'short',
      },
    ).format(date);
  }
}