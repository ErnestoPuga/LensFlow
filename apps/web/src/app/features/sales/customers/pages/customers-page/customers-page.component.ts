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
import { CustomersService } from '../../data-access/customers.service';
import { Customer } from '../../models/customer.models';

@Component({
  selector: 'lf-customers-page',
  imports: [ReactiveFormsModule],
  templateUrl: './customers-page.component.html',
  styleUrl: './customers-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CustomersPageComponent {
  private readonly customersService =
    inject(CustomersService);

  private readonly session =
    inject(AuthSessionStore);

  private readonly formBuilder =
    inject(FormBuilder);

  readonly customers = signal<Customer[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  readonly createModalOpen = signal(false);
  readonly creating = signal(false);
  readonly createError = signal<string | null>(null);

  readonly editModalOpen = signal(false);
  readonly editing = signal(false);
  readonly editError = signal<string | null>(null);
  readonly selectedCustomer =
    signal<Customer | null>(null);

  readonly statusModalOpen = signal(false);
  readonly statusUpdating = signal(false);
  readonly statusError = signal<string | null>(null);
  readonly statusCustomer =
    signal<Customer | null>(null);

  readonly successMessage =
    signal<string | null>(null);

  readonly canManage = computed(
    () =>
      this.session
        .user()
        ?.permissions.includes(
          AppPermissions.customers.manage,
        ) ?? false,
  );
  readonly searchTerm = signal('');
  readonly filteredCustomers = computed(
    () => {
      const term = this.searchTerm()
        .trim()
        .toLocaleLowerCase('es-MX');

      if (!term) {
        return this.customers();
      }

      return this.customers().filter(
        (customer) => {
          const searchableValues = [
            customer.code,
            customer.tradeName,
            customer.legalName,
            customer.taxId,
            customer.contactName,
            customer.phone,
            customer.email,
            customer.address,
            customer.city,
            customer.state,
            customer.postalCode,
          ];

          return searchableValues.some(
            (value) =>
              value
                ?.toLocaleLowerCase('es-MX')
                .includes(term),
          );
        },
      );
    },
  );
  readonly createForm =
    this.formBuilder.nonNullable.group({
      code: [
        '',
        [
          Validators.required,
          Validators.maxLength(30),
        ],
      ],

      tradeName: [
        '',
        [
          Validators.required,
          Validators.maxLength(150),
        ],
      ],

      legalName: [
        '',
        Validators.maxLength(200),
      ],

      taxId: [
        '',
        Validators.maxLength(20),
      ],

      contactName: [
        '',
        Validators.maxLength(150),
      ],

      phone: [
        '',
        Validators.maxLength(30),
      ],

      email: [
        '',
        [
          Validators.email,
          Validators.maxLength(150),
        ],
      ],

      address: [
        '',
        Validators.maxLength(300),
      ],

      city: [
        '',
        Validators.maxLength(100),
      ],

      state: [
        '',
        Validators.maxLength(100),
      ],

      postalCode: [
        '',
        Validators.maxLength(15),
      ],
    });

  readonly editForm =
    this.formBuilder.nonNullable.group({
      code: [
        '',
        [
          Validators.required,
          Validators.maxLength(30),
        ],
      ],

      tradeName: [
        '',
        [
          Validators.required,
          Validators.maxLength(150),
        ],
      ],

      legalName: [
        '',
        Validators.maxLength(200),
      ],

      taxId: [
        '',
        Validators.maxLength(20),
      ],

      contactName: [
        '',
        Validators.maxLength(150),
      ],

      phone: [
        '',
        Validators.maxLength(30),
      ],

      email: [
        '',
        [
          Validators.email,
          Validators.maxLength(150),
        ],
      ],

      address: [
        '',
        Validators.maxLength(300),
      ],

      city: [
        '',
        Validators.maxLength(100),
      ],

      state: [
        '',
        Validators.maxLength(100),
      ],

      postalCode: [
        '',
        Validators.maxLength(15),
      ],

        


    });

  constructor() {
    this.loadCustomers();
  }

  updateSearch(
    event: Event,
  ): void {
    const input =
      event.target as HTMLInputElement;

    this.searchTerm.set(input.value);
  }

  loadCustomers(): void {
    this.loading.set(true);
    this.error.set(null);

    this.customersService
      .getCustomers()
      .subscribe({
        next: (customers) => {
          this.customers.set(customers);
          this.loading.set(false);
        },

        error: (error: HttpErrorResponse) => {
          this.loading.set(false);

          if (error.status === 403) {
            this.error.set(
              'No tienes permiso para consultar ópticas y clientes.',
            );
            return;
          }

          this.error.set(
            'No fue posible cargar las ópticas y clientes.',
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

  createCustomer(): void {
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

    this.customersService
      .createCustomer({
        code: value.code.trim(),
        tradeName: value.tradeName.trim(),
        legalName: this.optional(value.legalName),
        taxId: this.optional(value.taxId),
        contactName:
          this.optional(value.contactName),
        phone: this.optional(value.phone),
        email: this.optional(value.email),
        address: this.optional(value.address),
        city: this.optional(value.city),
        state: this.optional(value.state),
        postalCode:
          this.optional(value.postalCode),
      })
      .subscribe({
        next: (customer) => {
          this.creating.set(false);
          this.createModalOpen.set(false);
          this.createForm.reset();

          this.successMessage.set(
            `La óptica ${customer.tradeName} fue creada correctamente.`,
          );

          this.loadCustomers();
        },

        error: (error: HttpErrorResponse) => {
          this.creating.set(false);

          if (error.status === 409) {
            this.createError.set(
              'Ya existe una óptica o cliente con ese código.',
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
              'No tienes permiso para crear clientes.',
            );
            return;
          }

          this.createError.set(
            'No fue posible crear la óptica o cliente.',
          );
        },
      });
  }

  openEditModal(customer: Customer): void {
    if (!this.canManage()) {
      return;
    }

    this.selectedCustomer.set(customer);
    this.editError.set(null);

    this.editForm.setValue({
      code: customer.code,
      tradeName: customer.tradeName,
      legalName: customer.legalName ?? '',
      taxId: customer.taxId ?? '',
      contactName: customer.contactName ?? '',
      phone: customer.phone ?? '',
      email: customer.email ?? '',
      address: customer.address ?? '',
      city: customer.city ?? '',
      state: customer.state ?? '',
      postalCode: customer.postalCode ?? '',
    });

    this.editModalOpen.set(true);
  }

  closeEditModal(): void {
    if (this.editing()) {
      return;
    }

    this.editModalOpen.set(false);
    this.editError.set(null);
    this.selectedCustomer.set(null);
    this.editForm.reset();
  }

  updateCustomer(): void {
    const customer =
      this.selectedCustomer();

    if (
      !customer ||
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

    this.customersService
      .updateCustomer(customer.id, {
        code: value.code.trim(),
        tradeName: value.tradeName.trim(),
        legalName: this.optional(value.legalName),
        taxId: this.optional(value.taxId),
        contactName:
          this.optional(value.contactName),
        phone: this.optional(value.phone),
        email: this.optional(value.email),
        address: this.optional(value.address),
        city: this.optional(value.city),
        state: this.optional(value.state),
        postalCode:
          this.optional(value.postalCode),
      })
      .subscribe({
        next: (updatedCustomer) => {
          this.editing.set(false);
          this.editModalOpen.set(false);
          this.selectedCustomer.set(null);
          this.editForm.reset();

          this.successMessage.set(
            `La óptica ${updatedCustomer.tradeName} fue actualizada correctamente.`,
          );

          this.loadCustomers();
        },

        error: (error: HttpErrorResponse) => {
          this.editing.set(false);

          if (error.status === 409) {
            this.editError.set(
              'Ya existe otro cliente con ese código.',
            );
            return;
          }

          if (error.status === 400) {
            this.editError.set(
              'Revisa la información capturada.',
            );
            return;
          }

          if (error.status === 404) {
            this.editError.set(
              'La óptica o cliente ya no existe.',
            );
            return;
          }

          this.editError.set(
            'No fue posible actualizar el cliente.',
          );
        },
      });
  }

  openStatusModal(
    customer: Customer,
  ): void {
    if (!this.canManage()) {
      return;
    }

    this.statusCustomer.set(customer);
    this.statusError.set(null);
    this.statusModalOpen.set(true);
  }

  closeStatusModal(): void {
    if (this.statusUpdating()) {
      return;
    }

    this.statusModalOpen.set(false);
    this.statusCustomer.set(null);
    this.statusError.set(null);
  }

  updateCustomerStatus(): void {
    const customer =
      this.statusCustomer();

    if (
      !customer ||
      !this.canManage()
    ) {
      return;
    }

    const newStatus =
      !customer.isActive;

    this.statusUpdating.set(true);
    this.statusError.set(null);

    this.customersService
      .updateCustomerStatus(
        customer.id,
        {
          isActive: newStatus,
        },
      )
      .subscribe({
        next: (updatedCustomer) => {
          this.statusUpdating.set(false);
          this.statusModalOpen.set(false);
          this.statusCustomer.set(null);

          this.successMessage.set(
            newStatus
              ? `${updatedCustomer.tradeName} fue activada correctamente.`
              : `${updatedCustomer.tradeName} fue desactivada correctamente.`,
          );

          this.loadCustomers();
        },

        error: () => {
          this.statusUpdating.set(false);

          this.statusError.set(
            'No fue posible actualizar el estado del cliente.',
          );
        },
      });
  }

  private optional(
    value: string,
  ): string | null {
    const clean = value.trim();

    return clean.length > 0
      ? clean
      : null;
  }
}