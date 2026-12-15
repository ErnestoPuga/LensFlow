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
import { CustomersService } from '../../../customers/data-access/customers.service';
import { Customer } from '../../../customers/models/customer.models';
import { CommercialConditionsService } from '../../data-access/commercial-conditions.service';
import { CommercialCondition } from '../../models/commercial-condition.models';

@Component({
  selector: 'lf-commercial-conditions-page',
  imports: [ReactiveFormsModule],
  templateUrl:
    './commercial-conditions-page.component.html',
  styleUrl:
    './commercial-conditions-page.component.scss',
  changeDetection:
    ChangeDetectionStrategy.OnPush,
})
export class CommercialConditionsPageComponent {
  private readonly service =
    inject(CommercialConditionsService);

  private readonly customersService =
    inject(CustomersService);

  private readonly session =
    inject(AuthSessionStore);

  private readonly formBuilder =
    inject(FormBuilder);

  readonly conditions =
    signal<CommercialCondition[]>([]);

  readonly customers =
    signal<Customer[]>([]);

  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly successMessage =
    signal<string | null>(null);

  readonly searchTerm = signal('');

  readonly createModalOpen = signal(false);
  readonly creating = signal(false);
  readonly createError =
    signal<string | null>(null);

  readonly editModalOpen = signal(false);
  readonly editing = signal(false);
  readonly editError =
    signal<string | null>(null);

  readonly selectedCondition =
    signal<CommercialCondition | null>(null);

  readonly statusModalOpen = signal(false);
  readonly statusUpdating = signal(false);
  readonly statusError =
    signal<string | null>(null);

  readonly statusCondition =
    signal<CommercialCondition | null>(null);

  readonly canManage = computed(
    () =>
      this.session
        .user()
        ?.permissions.includes(
          AppPermissions.commercialConditions.manage,
        ) ?? false,
  );

  readonly availableCustomers = computed(() => {
    const assignedIds =
      new Set(
        this.conditions().map(
          (condition) =>
            condition.opticalCustomerId,
        ),
      );

    return this.customers()
      .filter(
        (customer) =>
          customer.isActive &&
          !assignedIds.has(customer.id),
      )
      .sort((a, b) =>
        a.tradeName.localeCompare(
          b.tradeName,
          'es',
        ),
      );
  });

  readonly filteredConditions = computed(() => {
    const term = this.searchTerm()
      .trim()
      .toLocaleLowerCase('es-MX');

    if (!term) {
      return this.conditions();
    }

    return this.conditions().filter(
      (condition) =>
        [
          condition.opticalCustomerCode,
          condition.opticalCustomerTradeName,
          condition.notes,
        ].some((value) =>
          value
            ?.toLocaleLowerCase('es-MX')
            .includes(term),
        ),
    );
  });

  readonly createForm =
    this.formBuilder.nonNullable.group({
      opticalCustomerId: [
        '',
        Validators.required,
      ],

      discountPercent: [
        0,
        [
          Validators.required,
          Validators.min(0),
          Validators.max(100),
        ],
      ],

      creditEnabled: [false],

      creditDays: [
        0,
        [
          Validators.min(0),
          Validators.max(365),
        ],
      ],

      creditLimit: [
        0,
        Validators.min(0),
      ],

      notes: [
        '',
        Validators.maxLength(1000),
      ],
    });

  readonly editForm =
    this.formBuilder.nonNullable.group({
      discountPercent: [
        0,
        [
          Validators.required,
          Validators.min(0),
          Validators.max(100),
        ],
      ],

      creditEnabled: [false],

      creditDays: [
        0,
        [
          Validators.min(0),
          Validators.max(365),
        ],
      ],

      creditLimit: [
        0,
        Validators.min(0),
      ],

      notes: [
        '',
        Validators.maxLength(1000),
      ],
    });

  constructor() {
    this.loadConditions();
    this.loadCustomers();
  }

  loadConditions(): void {
    this.loading.set(true);
    this.error.set(null);

    this.service
      .getConditions()
      .subscribe({
        next: (conditions) => {
          this.conditions.set(conditions);
          this.loading.set(false);
        },

        error: () => {
          this.loading.set(false);
          this.error.set(
            'No fue posible cargar las condiciones comerciales.',
          );
        },
      });
  }

  loadCustomers(): void {
    this.customersService
      .getCustomers()
      .subscribe({
        next: (customers) =>
          this.customers.set(customers),
      });
  }

  updateSearch(event: Event): void {
    const input =
      event.target as HTMLInputElement;

    this.searchTerm.set(input.value);
  }

  openCreateModal(): void {
    this.createForm.reset({
      opticalCustomerId: '',
      discountPercent: 0,
      creditEnabled: false,
      creditDays: 0,
      creditLimit: 0,
      notes: '',
    });

    this.createError.set(null);
    this.createModalOpen.set(true);
  }

  closeCreateModal(): void {
    if (!this.creating()) {
      this.createModalOpen.set(false);
    }
  }

  createCondition(): void {
    if (this.createForm.invalid) {
      this.createForm.markAllAsTouched();
      return;
    }

    const value =
      this.createForm.getRawValue();

    if (
      value.creditEnabled &&
      (
        value.creditDays < 1 ||
        value.creditLimit <= 0
      )
    ) {
      this.createError.set(
        'Si el crédito está habilitado, captura días de crédito y un límite mayor a $0.',
      );
      return;
    }

    this.creating.set(true);
    this.createError.set(null);

    this.service
      .createCondition({
        opticalCustomerId:
          value.opticalCustomerId,

        discountPercent:
          value.discountPercent,

        creditEnabled:
          value.creditEnabled,

        creditDays:
          value.creditEnabled
            ? value.creditDays
            : 0,

        creditLimit:
          value.creditEnabled
            ? value.creditLimit
            : 0,

        notes:
          this.optional(value.notes),
      })
      .subscribe({
        next: (condition) => {
          this.creating.set(false);
          this.createModalOpen.set(false);

          this.successMessage.set(
            `Las condiciones de ${condition.opticalCustomerTradeName} fueron creadas correctamente.`,
          );

          this.loadConditions();
        },

        error: (
          error: HttpErrorResponse,
        ) => {
          this.creating.set(false);
          this.createError.set(
            this.errorMessage(error),
          );
        },
      });
  }

  openEditModal(
    condition: CommercialCondition,
  ): void {
    this.selectedCondition.set(condition);

    this.editForm.setValue({
      discountPercent:
        condition.discountPercent,

      creditEnabled:
        condition.creditEnabled,

      creditDays:
        condition.creditDays,

      creditLimit:
        condition.creditLimit,

      notes:
        condition.notes ?? '',
    });

    this.editError.set(null);
    this.editModalOpen.set(true);
  }

  closeEditModal(): void {
    if (!this.editing()) {
      this.editModalOpen.set(false);
      this.selectedCondition.set(null);
    }
  }

  updateCondition(): void {
    const condition =
      this.selectedCondition();

    if (
      !condition ||
      this.editForm.invalid
    ) {
      this.editForm.markAllAsTouched();
      return;
    }

    const value =
      this.editForm.getRawValue();

    if (
      value.creditEnabled &&
      (
        value.creditDays < 1 ||
        value.creditLimit <= 0
      )
    ) {
      this.editError.set(
        'Si el crédito está habilitado, captura días de crédito y un límite mayor a $0.',
      );
      return;
    }

    this.editing.set(true);
    this.editError.set(null);

    this.service
      .updateCondition(
        condition.id,
        {
          discountPercent:
            value.discountPercent,

          creditEnabled:
            value.creditEnabled,

          creditDays:
            value.creditEnabled
              ? value.creditDays
              : 0,

          creditLimit:
            value.creditEnabled
              ? value.creditLimit
              : 0,

          notes:
            this.optional(value.notes),
        },
      )
      .subscribe({
        next: (updated) => {
          this.editing.set(false);
          this.editModalOpen.set(false);
          this.selectedCondition.set(null);

          this.successMessage.set(
            `Las condiciones de ${updated.opticalCustomerTradeName} fueron actualizadas.`,
          );

          this.loadConditions();
        },

        error: (
          error: HttpErrorResponse,
        ) => {
          this.editing.set(false);

          this.editError.set(
            this.errorMessage(error),
          );
        },
      });
  }

  openStatusModal(
    condition: CommercialCondition,
  ): void {
    this.statusCondition.set(condition);
    this.statusError.set(null);
    this.statusModalOpen.set(true);
  }

  closeStatusModal(): void {
    if (!this.statusUpdating()) {
      this.statusModalOpen.set(false);
      this.statusCondition.set(null);
    }
  }

  updateStatus(): void {
    const condition =
      this.statusCondition();

    if (!condition) {
      return;
    }

    const newStatus =
      !condition.isActive;

    this.statusUpdating.set(true);

    this.service
      .updateStatus(
        condition.id,
        {
          isActive: newStatus,
        },
      )
      .subscribe({
        next: (updated) => {
          this.statusUpdating.set(false);
          this.statusModalOpen.set(false);
          this.statusCondition.set(null);

          this.successMessage.set(
            newStatus
              ? `Las condiciones de ${updated.opticalCustomerTradeName} fueron activadas.`
              : `Las condiciones de ${updated.opticalCustomerTradeName} fueron desactivadas.`,
          );

          this.loadConditions();
        },

        error: () => {
          this.statusUpdating.set(false);
          this.statusError.set(
            'No fue posible cambiar el estado.',
          );
        },
      });
  }

  private optional(
    value: string,
  ): string | null {
    const clean = value.trim();

    return clean || null;
  }

  private errorMessage(
    error: HttpErrorResponse,
  ): string {
    switch (error.error?.code) {
      case 'COMMERCIAL_CONDITION_ALREADY_EXISTS':
        return 'La óptica ya tiene condiciones comerciales.';

      case 'CUSTOMER_INACTIVE':
        return 'La óptica seleccionada está inactiva.';

      case 'INVALID_DISCOUNT_PERCENT':
        return 'El descuento debe estar entre 0% y 100%.';

      case 'INVALID_CREDIT_DAYS':
        return 'Los días de crédito deben estar entre 1 y 365.';

      case 'INVALID_CREDIT_LIMIT':
        return 'El límite de crédito debe ser mayor a $0.';
    }

    return 'No fue posible completar la operación.';
  }
}