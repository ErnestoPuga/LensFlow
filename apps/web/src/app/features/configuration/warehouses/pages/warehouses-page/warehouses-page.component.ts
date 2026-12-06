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

import { BranchesService } from '../../../branches/data-access/branches.service';
import { Branch } from '../../../branches/models/branch.models';

import { WarehousesService } from '../../data-access/warehouses.service';
import { Warehouse } from '../../models/warehouse.models';

@Component({
  selector: 'lf-warehouses-page',
  imports: [ReactiveFormsModule],
  templateUrl: './warehouses-page.component.html',
  styleUrl: './warehouses-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WarehousesPageComponent {
  private readonly warehousesService =
    inject(WarehousesService);

  private readonly branchesService =
    inject(BranchesService);

  private readonly session =
    inject(AuthSessionStore);

  private readonly formBuilder =
    inject(FormBuilder);

  readonly warehouses = signal<Warehouse[]>([]);
  readonly branches = signal<Branch[]>([]);

  readonly loading = signal(true);
  readonly branchesLoading = signal(true);

  readonly error = signal<string | null>(null);
  readonly branchesError = signal<string | null>(null);

  readonly createModalOpen = signal(false);
  readonly creating = signal(false);
  readonly createError = signal<string | null>(null);

  readonly successMessage =
    signal<string | null>(null);

  readonly editModalOpen = signal(false);
  readonly editing = signal(false);
  readonly editError = signal<string | null>(null);

  readonly selectedWarehouse =
    signal<Warehouse | null>(null);

  readonly statusModalOpen = signal(false);
  readonly statusUpdating = signal(false);
  readonly statusError = signal<string | null>(null);

  readonly statusWarehouse =
    signal<Warehouse | null>(null);

  readonly canManage = computed(
    () =>
      this.session
        .user()
        ?.permissions.includes(
          AppPermissions.warehouses.manage,
        ) ?? false,
  );

  readonly activeBranches = computed(
    () =>
      this.branches().filter(
        (branch) => branch.isActive,
      ),
  );

  readonly createForm =
    this.formBuilder.nonNullable.group({
      branchId: [
        '',
        Validators.required,
      ],

      code: [
        '',
        [
          Validators.required,
          Validators.maxLength(50),
        ],
      ],

      name: [
        '',
        [
          Validators.required,
          Validators.maxLength(150),
        ],
      ],

      description: [''],
    });

  readonly editForm =
    this.formBuilder.nonNullable.group({
      code: [
        '',
        [
          Validators.required,
          Validators.maxLength(50),
        ],
      ],

      name: [
        '',
        [
          Validators.required,
          Validators.maxLength(150),
        ],
      ],

      description: [''],
    });

  constructor() {
    this.loadWarehouses();
    this.loadBranches();
  }

  loadWarehouses(): void {
    this.loading.set(true);
    this.error.set(null);

    this.warehousesService
      .getWarehouses()
      .subscribe({
        next: (warehouses) => {
          this.warehouses.set(warehouses);
          this.loading.set(false);
        },

        error: (error: HttpErrorResponse) => {
          this.loading.set(false);

          if (error.status === 403) {
            this.error.set(
              'No tienes permiso para consultar almacenes.',
            );
            return;
          }

          this.error.set(
            'No fue posible cargar los almacenes.',
          );
        },
      });
  }

  loadBranches(): void {
    this.branchesLoading.set(true);
    this.branchesError.set(null);

    this.branchesService
      .getBranches()
      .subscribe({
        next: (branches) => {
          this.branches.set(branches);
          this.branchesLoading.set(false);
        },

        error: () => {
          this.branchesLoading.set(false);

          this.branchesError.set(
            'No fue posible cargar las sucursales.',
          );
        },
      });
  }

  branchName(branchId: string): string {
    return (
      this.branches().find(
        (branch) => branch.id === branchId,
      )?.name ?? 'Sucursal no disponible'
    );
  }

  openCreateModal(): void {
    if (
      !this.canManage() ||
      this.activeBranches().length === 0
    ) {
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

  createWarehouse(): void {
    if (
      !this.canManage() ||
      this.createForm.invalid
    ) {
      this.createForm.markAllAsTouched();
      return;
    }

    const value =
      this.createForm.getRawValue();

    this.creating.set(true);
    this.createError.set(null);
    this.successMessage.set(null);

    this.warehousesService
      .createWarehouse({
        branchId: value.branchId,
        code: value.code.trim(),
        name: value.name.trim(),
        description:
          value.description.trim() || null,
      })
      .subscribe({
        next: (warehouse) => {
          this.creating.set(false);
          this.createModalOpen.set(false);
          this.createForm.reset();

          this.successMessage.set(
            `El almacén ${warehouse.name} fue creado correctamente.`,
          );

          this.loadWarehouses();
        },

        error: (error: HttpErrorResponse) => {
          this.creating.set(false);

          if (error.status === 409) {
            this.createError.set(
              'Ya existe un almacén con ese código dentro de la sucursal seleccionada.',
            );
            return;
          }

          if (error.status === 400) {
            this.createError.set(
              'Revisa la información capturada. La sucursal debe existir y estar activa.',
            );
            return;
          }

          if (error.status === 403) {
            this.createError.set(
              'No tienes permiso para crear almacenes.',
            );
            return;
          }

          this.createError.set(
            'No fue posible crear el almacén.',
          );
        },
      });
  }

  openEditModal(
    warehouse: Warehouse,
  ): void {
    if (!this.canManage()) {
      return;
    }

    this.selectedWarehouse.set(warehouse);
    this.editError.set(null);

    this.editForm.setValue({
      code: warehouse.code,
      name: warehouse.name,
      description:
        warehouse.description ?? '',
    });

    this.editModalOpen.set(true);
  }

  closeEditModal(): void {
    if (this.editing()) {
      return;
    }

    this.editModalOpen.set(false);
    this.editError.set(null);
    this.selectedWarehouse.set(null);
    this.editForm.reset();
  }

  updateWarehouse(): void {
    const warehouse =
      this.selectedWarehouse();

    if (
      !warehouse ||
      !this.canManage()
    ) {
      return;
    }

    if (this.editForm.invalid) {
      this.editForm.markAllAsTouched();
      return;
    }

    const value =
      this.editForm.getRawValue();

    this.editing.set(true);
    this.editError.set(null);
    this.successMessage.set(null);

    this.warehousesService
      .updateWarehouse(
        warehouse.id,
        {
          code: value.code.trim(),
          name: value.name.trim(),
          description:
            value.description.trim() || null,
        },
      )
      .subscribe({
        next: (updatedWarehouse) => {
          this.editing.set(false);
          this.editModalOpen.set(false);

          this.selectedWarehouse.set(null);
          this.editForm.reset();

          this.successMessage.set(
            `El almacén ${updatedWarehouse.name} fue actualizado correctamente.`,
          );

          this.loadWarehouses();
        },

        error: (error: HttpErrorResponse) => {
          this.editing.set(false);

          if (error.status === 409) {
            this.editError.set(
              'Ya existe otro almacén con ese código dentro de esta sucursal.',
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
              'No tienes permiso para editar almacenes.',
            );
            return;
          }

          if (error.status === 404) {
            this.editError.set(
              'El almacén ya no existe.',
            );
            return;
          }

          this.editError.set(
            'No fue posible actualizar el almacén.',
          );
        },
      });
  }

  openStatusModal(
    warehouse: Warehouse,
  ): void {
    if (!this.canManage()) {
      return;
    }

    this.statusWarehouse.set(warehouse);
    this.statusError.set(null);
    this.statusModalOpen.set(true);
  }

  closeStatusModal(): void {
    if (this.statusUpdating()) {
      return;
    }

    this.statusModalOpen.set(false);
    this.statusWarehouse.set(null);
    this.statusError.set(null);
  }

  updateWarehouseStatus(): void {
    const warehouse =
      this.statusWarehouse();

    if (
      !warehouse ||
      !this.canManage()
    ) {
      return;
    }

    const newStatus =
      !warehouse.isActive;

    this.statusUpdating.set(true);
    this.statusError.set(null);
    this.successMessage.set(null);

    this.warehousesService
      .updateWarehouseStatus(
        warehouse.id,
        {
          isActive: newStatus,
        },
      )
      .subscribe({
        next: (updatedWarehouse) => {
          this.statusUpdating.set(false);
          this.statusModalOpen.set(false);
          this.statusWarehouse.set(null);

          this.successMessage.set(
            newStatus
              ? `El almacén ${updatedWarehouse.name} fue activado correctamente.`
              : `El almacén ${updatedWarehouse.name} fue desactivado correctamente.`,
          );

          this.loadWarehouses();
        },

        error: (error: HttpErrorResponse) => {
          this.statusUpdating.set(false);

          if (error.status === 403) {
            this.statusError.set(
              'No tienes permiso para cambiar el estado de almacenes.',
            );
            return;
          }

          if (error.status === 404) {
            this.statusError.set(
              'El almacén ya no existe.',
            );
            return;
          }

          this.statusError.set(
            'No fue posible actualizar el estado del almacén.',
          );
        },
      });
  }
}