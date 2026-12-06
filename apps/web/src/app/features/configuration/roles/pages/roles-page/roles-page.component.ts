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
import { RolesService } from '../../data-access/roles.service';
import {
  RoleListItem,
  RolePermissions,
} from '../../models/role.models';

import {
  permissionGroups,
} from '../../models/permission-catalog';

@Component({
  selector: 'lf-roles-page',
  imports: [ReactiveFormsModule],
  templateUrl: './roles-page.component.html',
  styleUrl: './roles-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RolesPageComponent {
  private readonly rolesService = inject(RolesService);
  private readonly session = inject(AuthSessionStore);
  private readonly formBuilder = inject(FormBuilder);

  readonly roles = signal<RoleListItem[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  readonly createModalOpen = signal(false);
  readonly creating = signal(false);
  readonly createError = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  readonly permissionsModalOpen = signal(false);
  readonly permissionsLoading = signal(false);
  readonly permissionsSaving = signal(false);
  readonly permissionsError =
    signal<string | null>(null);
  readonly selectedRole =
    signal<RoleListItem | null>(null);
  readonly rolePermissions =
    signal<RolePermissions | null>(null);
  readonly selectedPermissions =
    signal<string[]>([]);

  readonly permissionGroups = permissionGroups;

  readonly canManage = computed(
    () =>
      this.session
        .user()
        ?.permissions.includes(
          AppPermissions.roles.manage,
        ) ?? false,
  );

  readonly selectedRoleProtected = computed(
    () =>
      this.selectedRole()
        ?.name.toLowerCase() === 'administrator',
  );

  readonly createForm =
    this.formBuilder.nonNullable.group({
      name: [
        '',
        [
          Validators.required,
          Validators.maxLength(100),
        ],
      ],
    });

  constructor() {
    this.loadRoles();
  }

  loadRoles(): void {
    this.loading.set(true);
    this.error.set(null);

    this.rolesService.getRoles().subscribe({
      next: (roles) => {
        this.roles.set(roles);
        this.loading.set(false);
      },

      error: (error: HttpErrorResponse) => {
        this.loading.set(false);

        if (error.status === 403) {
          this.error.set(
            'No tienes permiso para consultar roles.',
          );
          return;
        }

        this.error.set(
          'No fue posible cargar los roles.',
        );
      },
    });
  }

  openCreateModal(): void {
    if (!this.canManage()) {
      return;
    }

    this.createError.set(null);
    this.createForm.reset();
    this.createModalOpen.set(true);
  }

  closeCreateModal(): void {
    if (this.creating()) {
      return;
    }

    this.createModalOpen.set(false);
    this.createError.set(null);
    this.createForm.reset();
  }

  createRole(): void {
    if (
      !this.canManage() ||
      this.createForm.invalid
    ) {
      this.createForm.markAllAsTouched();
      return;
    }

    const name =
      this.createForm.controls.name.value.trim();

    this.creating.set(true);
    this.createError.set(null);
    this.successMessage.set(null);

    this.rolesService
      .createRole({ name })
      .subscribe({
        next: (role) => {
          this.creating.set(false);
          this.createModalOpen.set(false);
          this.createForm.reset();

          this.successMessage.set(
            `El rol ${role.name} fue creado correctamente.`,
          );

          this.loadRoles();
        },

        error: (error: HttpErrorResponse) => {
          this.creating.set(false);

          if (error.status === 409) {
            this.createError.set(
              'Ya existe un rol con ese nombre.',
            );
            return;
          }

          if (error.status === 400) {
            this.createError.set(
              'Ingresa un nombre válido para el rol.',
            );
            return;
          }

          if (error.status === 403) {
            this.createError.set(
              'No tienes permiso para crear roles.',
            );
            return;
          }

          this.createError.set(
            'No fue posible crear el rol.',
          );
        },
      });
  }

  openPermissionsModal(
    role: RoleListItem,
  ): void {
    this.selectedRole.set(role);
    this.rolePermissions.set(null);

    this.selectedPermissions.set([]);

    this.permissionsError.set(null);
    this.permissionsLoading.set(true);

    this.permissionsModalOpen.set(true);

    this.rolesService
      .getRolePermissions(role.id)
      .subscribe({
        next: (response) => {
          this.rolePermissions.set(response);

          this.selectedPermissions.set(
            response.permissions,
          );

          this.permissionsLoading.set(false);
        },

        error: (error: HttpErrorResponse) => {
          this.permissionsLoading.set(false);

          if (error.status === 404) {
            this.permissionsError.set(
              'El rol ya no existe.',
            );
            return;
          }

          if (error.status === 403) {
            this.permissionsError.set(
              'No tienes permiso para consultar los permisos de este rol.',
            );
            return;
          }

          this.permissionsError.set(
            'No fue posible cargar los permisos del rol.',
          );
        },
      });
  }

  closePermissionsModal(): void {
    if (this.permissionsSaving()) {
      return;
    }

    this.permissionsModalOpen.set(false);
    this.permissionsLoading.set(false);
    this.permissionsError.set(null);

    this.selectedRole.set(null);
    this.rolePermissions.set(null);

    this.selectedPermissions.set([]);
  }

  isPermissionSelected(
    permission: string,
  ): boolean {
    return this.selectedPermissions()
      .includes(permission);
  }

  togglePermission(
    permission: string,
  ): void {
    if (
      !this.canManage() ||
      this.selectedRoleProtected()
    ) {
      return;
    }

    const current =
      this.selectedPermissions();

    if (current.includes(permission)) {
      this.selectedPermissions.set(
        current.filter(
          (item) => item !== permission,
        ),
      );

      return;
    }

    this.selectedPermissions.set([
      ...current,
      permission,
    ]);
  }

  savePermissions(): void {
    const role = this.selectedRole();

    if (
      !role ||
      !this.canManage() ||
      this.selectedRoleProtected()
    ) {
      return;
    }

    this.permissionsSaving.set(true);
    this.permissionsError.set(null);
    this.successMessage.set(null);

    this.rolesService
      .updateRolePermissions(
        role.id,
        {
          permissions:
            this.selectedPermissions(),
        },
      )
      .subscribe({
        next: (response) => {
          this.permissionsSaving.set(false);

          this.rolePermissions.set(response);

          this.selectedPermissions.set(
            response.permissions,
          );

          this.successMessage.set(
            `Los permisos del rol ${response.name} fueron actualizados correctamente.`,
          );

          this.closePermissionsModal();
        },

        error: (error: HttpErrorResponse) => {
          this.permissionsSaving.set(false);

          if (error.status === 409) {
            this.permissionsError.set(
              'El rol Administrator es un rol protegido del sistema y sus permisos no pueden modificarse.',
            );
            return;
          }

          if (error.status === 400) {
            this.permissionsError.set(
              'Uno o más permisos seleccionados no son válidos.',
            );
            return;
          }

          if (error.status === 403) {
            this.permissionsError.set(
              'No tienes permiso para modificar este rol.',
            );
            return;
          }

          if (error.status === 404) {
            this.permissionsError.set(
              'El rol ya no existe.',
            );
            return;
          }

          this.permissionsError.set(
            'No fue posible actualizar los permisos.',
          );
        },
      });
  }
}