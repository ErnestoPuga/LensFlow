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
import { BranchesService } from '../../data-access/branches.service';
import { Branch } from '../../models/branch.models';

@Component({
  selector: 'lf-branches-page',
  imports: [ReactiveFormsModule],
  templateUrl: './branches-page.component.html',
  styleUrl: './branches-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BranchesPageComponent {
  private readonly branchesService =
    inject(BranchesService);

  private readonly session =
    inject(AuthSessionStore);

  private readonly formBuilder =
    inject(FormBuilder);

  readonly branches = signal<Branch[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  readonly createModalOpen = signal(false);
  readonly creating = signal(false);
  readonly createError = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  readonly editModalOpen = signal(false);
  readonly editing = signal(false);
  readonly editError = signal<string | null>(null);
  readonly selectedBranch = signal<Branch | null>(null);

  readonly statusModalOpen = signal(false);
  readonly statusUpdating = signal(false);
  readonly statusError = signal<string | null>(null);
  readonly statusBranch = signal<Branch | null>(null);

  readonly canManage = computed(
    () =>
      this.session
        .user()
        ?.permissions.includes(
          AppPermissions.branches.manage,
        ) ?? false,
  );

  readonly createForm =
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

      address: [''],
      city: [''],
      state: [''],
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

      address: [''],
      city: [''],
      state: [''],
    });

  constructor() {
    this.loadBranches();
  }

  loadBranches(): void {
    this.loading.set(true);
    this.error.set(null);

    this.branchesService
      .getBranches()
      .subscribe({
        next: (branches) => {
          this.branches.set(branches);
          this.loading.set(false);
        },

        error: (error: HttpErrorResponse) => {
          this.loading.set(false);

          if (error.status === 403) {
            this.error.set(
              'No tienes permiso para consultar sucursales.',
            );
            return;
          }

          this.error.set(
            'No fue posible cargar las sucursales.',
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

  createBranch(): void {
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

    this.branchesService
      .createBranch({
        code: value.code.trim(),
        name: value.name.trim(),

        address:
          value.address.trim() || null,

        city:
          value.city.trim() || null,

        state:
          value.state.trim() || null,
      })
      .subscribe({
        next: (branch) => {
          this.creating.set(false);
          this.createModalOpen.set(false);
          this.createForm.reset();

          this.successMessage.set(
            `La sucursal ${branch.name} fue creada correctamente.`,
          );

          this.loadBranches();
        },

        error: (error: HttpErrorResponse) => {
          this.creating.set(false);

          if (error.status === 409) {
            this.createError.set(
              'Ya existe una sucursal con ese código.',
            );
            return;
          }

          if (error.status === 400) {
            this.createError.set(
              'Revisa la información capturada.',
            );
            return;
          }

          if (error.status === 403) {
            this.createError.set(
              'No tienes permiso para crear sucursales.',
            );
            return;
          }

          this.createError.set(
            'No fue posible crear la sucursal.',
          );
        },
      });
  }

  openEditModal(branch: Branch): void {
    if (!this.canManage()) {
      return;
    }

    this.selectedBranch.set(branch);
    this.editError.set(null);

    this.editForm.setValue({
      code: branch.code,
      name: branch.name,
      address: branch.address ?? '',
      city: branch.city ?? '',
      state: branch.state ?? '',
    });

    this.editModalOpen.set(true);
  }

  closeEditModal(): void {
    if (this.editing()) {
      return;
    }

    this.editModalOpen.set(false);
    this.editError.set(null);
    this.selectedBranch.set(null);
    this.editForm.reset();
  }

  updateBranch(): void {
    const branch = this.selectedBranch();

    if (
      !branch ||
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

    this.branchesService
      .updateBranch(branch.id, {
        code: value.code.trim(),
        name: value.name.trim(),

        address:
          value.address.trim() || null,

        city:
          value.city.trim() || null,

        state:
          value.state.trim() || null,
      })
      .subscribe({
        next: (updatedBranch) => {
          this.editing.set(false);
          this.editModalOpen.set(false);
          this.selectedBranch.set(null);
          this.editForm.reset();

          this.successMessage.set(
            `La sucursal ${updatedBranch.name} fue actualizada correctamente.`,
          );

          this.loadBranches();
        },

        error: (error: HttpErrorResponse) => {
          this.editing.set(false);

          if (error.status === 409) {
            this.editError.set(
              'Ya existe otra sucursal con ese código.',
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
              'No tienes permiso para editar sucursales.',
            );
            return;
          }

          if (error.status === 404) {
            this.editError.set(
              'La sucursal ya no existe.',
            );
            return;
          }

          this.editError.set(
            'No fue posible actualizar la sucursal.',
          );
        },
      });
  }

  openStatusModal(branch: Branch): void {
    if (!this.canManage()) {
      return;
    }

    this.statusBranch.set(branch);
    this.statusError.set(null);
    this.statusModalOpen.set(true);
  }

  closeStatusModal(): void {
    if (this.statusUpdating()) {
      return;
    }

    this.statusModalOpen.set(false);
    this.statusBranch.set(null);
    this.statusError.set(null);
  }

  updateBranchStatus(): void {
    const branch = this.statusBranch();

    if (
      !branch ||
      !this.canManage()
    ) {
      return;
    }

    const newStatus =
      !branch.isActive;

    this.statusUpdating.set(true);
    this.statusError.set(null);
    this.successMessage.set(null);

    this.branchesService
      .updateBranchStatus(
        branch.id,
        {
          isActive: newStatus,
        },
      )
      .subscribe({
        next: (updatedBranch) => {
          this.statusUpdating.set(false);
          this.statusModalOpen.set(false);
          this.statusBranch.set(null);

          this.successMessage.set(
            newStatus
              ? `La sucursal ${updatedBranch.name} fue activada correctamente.`
              : `La sucursal ${updatedBranch.name} fue desactivada correctamente.`,
          );

          this.loadBranches();
        },

        error: (error: HttpErrorResponse) => {
          this.statusUpdating.set(false);

          if (error.status === 403) {
            this.statusError.set(
              'No tienes permiso para cambiar el estado de sucursales.',
            );
            return;
          }

          if (error.status === 404) {
            this.statusError.set(
              'La sucursal ya no existe.',
            );
            return;
          }

          this.statusError.set(
            'No fue posible actualizar el estado de la sucursal.',
          );
        },
      });
  }
}