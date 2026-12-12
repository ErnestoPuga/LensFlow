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
import { PatientsService } from '../../data-access/patients.service';
import { Patient } from '../../models/patient.models';

@Component({
  selector: 'lf-patients-page',
  imports: [ReactiveFormsModule],
  templateUrl: './patients-page.component.html',
  styleUrl: './patients-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PatientsPageComponent {
  private readonly patientsService =
    inject(PatientsService);

  private readonly customersService =
    inject(CustomersService);

  private readonly session =
    inject(AuthSessionStore);

  private readonly formBuilder =
    inject(FormBuilder);

  readonly patients = signal<Patient[]>([]);
  readonly customers = signal<Customer[]>([]);

  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  readonly customersLoading = signal(true);
  readonly customersError =
    signal<string | null>(null);

  readonly createModalOpen = signal(false);
  readonly creating = signal(false);
  readonly createError =
    signal<string | null>(null);

  readonly editModalOpen = signal(false);
  readonly editing = signal(false);
  readonly editError =
    signal<string | null>(null);

  readonly selectedPatient =
    signal<Patient | null>(null);

  readonly statusModalOpen = signal(false);
  readonly statusUpdating = signal(false);
  readonly statusError =
    signal<string | null>(null);

  readonly statusPatient =
    signal<Patient | null>(null);

  readonly successMessage =
    signal<string | null>(null);

  readonly today =
    new Date().toISOString().split('T')[0];

  readonly canManage = computed(
    () =>
      this.session
        .user()
        ?.permissions.includes(
          AppPermissions.patients.manage,
        ) ?? false,
  );

  readonly activeCustomers = computed(
    () =>
      this.customers()
        .filter((customer) => customer.isActive)
        .sort((a, b) =>
          a.tradeName.localeCompare(
            b.tradeName,
            'es',
          ),
        ),
  );

  readonly filteredPatients = computed(
    () => {
      const term = this.searchTerm()
        .trim()
        .toLocaleLowerCase('es-MX');

      if (!term) {
        return this.patients();
      }

      return this.patients().filter(
        (patient) => {
          const searchableValues = [
            patient.firstName,
            patient.lastName,
            patient.secondLastName,
            patient.phone,
            patient.email,
            patient.opticalCustomerCode,
            patient.opticalCustomerTradeName,
            patient.notes,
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

  readonly editCustomerOptions = computed(
    () => {
      const patient = this.selectedPatient();

      if (!patient) {
        return this.activeCustomers();
      }

      return this.customers()
        .filter(
          (customer) =>
            customer.isActive ||
            customer.id ===
              patient.opticalCustomerId,
        )
        .sort((a, b) =>
          a.tradeName.localeCompare(
            b.tradeName,
            'es',
          ),
        );
    },
  );

  readonly createForm =
    this.formBuilder.nonNullable.group({
      opticalCustomerId: [
        '',
        Validators.required,
      ],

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

      secondLastName: [
        '',
        Validators.maxLength(100),
      ],

      birthDate: [''],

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

      notes: [
        '',
        Validators.maxLength(1000),
      ],
    });

  readonly editForm =
    this.formBuilder.nonNullable.group({
      opticalCustomerId: [
        '',
        Validators.required,
      ],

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

      secondLastName: [
        '',
        Validators.maxLength(100),
      ],

      birthDate: [''],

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

      notes: [
        '',
        Validators.maxLength(1000),
      ],
    });

  constructor() {
    this.loadPatients();
    this.loadCustomers();
  }
  readonly searchTerm = signal('');
  loadPatients(): void {
    this.loading.set(true);
    this.error.set(null);

    this.patientsService
      .getPatients()
      .subscribe({
        next: (patients) => {
          this.patients.set(patients);
          this.loading.set(false);
        },

        error: (error: HttpErrorResponse) => {
          this.loading.set(false);

          if (error.status === 403) {
            this.error.set(
              'No tienes permiso para consultar pacientes.',
            );
            return;
          }

          this.error.set(
            'No fue posible cargar los pacientes.',
          );
        },
      });
  }

  loadCustomers(): void {
    this.customersLoading.set(true);
    this.customersError.set(null);

    this.customersService
      .getCustomers()
      .subscribe({
        next: (customers) => {
          this.customers.set(customers);
          this.customersLoading.set(false);
        },

        error: () => {
          this.customersLoading.set(false);

          this.customersError.set(
            'No fue posible cargar las ópticas disponibles.',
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

  createPatient(): void {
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

    this.patientsService
      .createPatient({
        opticalCustomerId:
          value.opticalCustomerId,

        firstName:
          value.firstName.trim(),

        lastName:
          value.lastName.trim(),

        secondLastName:
          this.optional(
            value.secondLastName,
          ),

        birthDate:
          this.optional(value.birthDate),

        phone:
          this.optional(value.phone),

        email:
          this.optional(value.email),

        notes:
          this.optional(value.notes),
      })
      .subscribe({
        next: (patient) => {
          this.creating.set(false);
          this.createModalOpen.set(false);
          this.createForm.reset();

          this.successMessage.set(
            `El paciente ${this.fullName(patient)} fue creado correctamente.`,
          );

          this.loadPatients();
        },

        error: (error: HttpErrorResponse) => {
          this.creating.set(false);

          this.createError.set(
            this.patientErrorMessage(
              error,
              'No fue posible crear el paciente.',
            ),
          );
        },
      });
  }

  openEditModal(
    patient: Patient,
  ): void {
    if (!this.canManage()) {
      return;
    }

    this.selectedPatient.set(patient);
    this.editError.set(null);

    this.editForm.setValue({
      opticalCustomerId:
        patient.opticalCustomerId,

      firstName:
        patient.firstName,

      lastName:
        patient.lastName,

      secondLastName:
        patient.secondLastName ?? '',

      birthDate:
        patient.birthDate ?? '',

      phone:
        patient.phone ?? '',

      email:
        patient.email ?? '',

      notes:
        patient.notes ?? '',
    });

    this.editModalOpen.set(true);
  }

  closeEditModal(): void {
    if (this.editing()) {
      return;
    }

    this.editModalOpen.set(false);
    this.editError.set(null);
    this.selectedPatient.set(null);
    this.editForm.reset();
  }

  updatePatient(): void {
    const patient =
      this.selectedPatient();

    if (
      !patient ||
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

    this.patientsService
      .updatePatient(
        patient.id,
        {
          opticalCustomerId:
            value.opticalCustomerId,

          firstName:
            value.firstName.trim(),

          lastName:
            value.lastName.trim(),

          secondLastName:
            this.optional(
              value.secondLastName,
            ),

          birthDate:
            this.optional(
              value.birthDate,
            ),

          phone:
            this.optional(value.phone),

          email:
            this.optional(value.email),

          notes:
            this.optional(value.notes),
        },
      )
      .subscribe({
        next: (updatedPatient) => {
          this.editing.set(false);
          this.editModalOpen.set(false);
          this.selectedPatient.set(null);
          this.editForm.reset();

          this.successMessage.set(
            `El paciente ${this.fullName(updatedPatient)} fue actualizado correctamente.`,
          );

          this.loadPatients();
        },

        error: (error: HttpErrorResponse) => {
          this.editing.set(false);

          this.editError.set(
            this.patientErrorMessage(
              error,
              'No fue posible actualizar el paciente.',
            ),
          );
        },
      });
  }

  openStatusModal(
    patient: Patient,
  ): void {
    if (!this.canManage()) {
      return;
    }

    this.statusPatient.set(patient);
    this.statusError.set(null);
    this.statusModalOpen.set(true);
  }

  closeStatusModal(): void {
    if (this.statusUpdating()) {
      return;
    }

    this.statusModalOpen.set(false);
    this.statusPatient.set(null);
    this.statusError.set(null);
  }

  updatePatientStatus(): void {
    const patient =
      this.statusPatient();

    if (
      !patient ||
      !this.canManage()
    ) {
      return;
    }

    const newStatus =
      !patient.isActive;

    this.statusUpdating.set(true);
    this.statusError.set(null);
    this.successMessage.set(null);

    this.patientsService
      .updatePatientStatus(
        patient.id,
        {
          isActive: newStatus,
        },
      )
      .subscribe({
        next: (updatedPatient) => {
          this.statusUpdating.set(false);
          this.statusModalOpen.set(false);
          this.statusPatient.set(null);

          this.successMessage.set(
            newStatus
              ? `${this.fullName(updatedPatient)} fue activado correctamente.`
              : `${this.fullName(updatedPatient)} fue desactivado correctamente.`,
          );

          this.loadPatients();
        },

        error: (error: HttpErrorResponse) => {
          this.statusUpdating.set(false);

          if (error.status === 404) {
            this.statusError.set(
              'El paciente ya no existe.',
            );
            return;
          }

          if (error.status === 403) {
            this.statusError.set(
              'No tienes permiso para cambiar el estado del paciente.',
            );
            return;
          }

          this.statusError.set(
            'No fue posible actualizar el estado del paciente.',
          );
        },
      });
  }

  fullName(
    patient: Patient,
  ): string {
    return [
      patient.firstName,
      patient.lastName,
      patient.secondLastName,
    ]
      .filter(Boolean)
      .join(' ');
  }

  updateSearch(
    event: Event,
  ): void {
    const input =
      event.target as HTMLInputElement;

    this.searchTerm.set(input.value);
  }

  private optional(
    value: string,
  ): string | null {
    const clean = value.trim();

    return clean.length > 0
      ? clean
      : null;
  }

  private patientErrorMessage(
    error: HttpErrorResponse,
    fallback: string,
  ): string {
    const code =
      error.error?.code as
        | string
        | undefined;

    switch (code) {
      case 'CUSTOMER_NOT_FOUND':
        return 'La óptica seleccionada ya no existe.';

      case 'CUSTOMER_INACTIVE':
        return 'La óptica seleccionada está inactiva. Selecciona una óptica activa.';

      case 'INVALID_EMAIL':
        return 'El correo electrónico no es válido.';

      case 'INVALID_BIRTH_DATE':
        return 'La fecha de nacimiento no puede estar en el futuro.';

      case 'INVALID_NAME':
      case 'INVALID_REQUEST':
        return 'Revisa el nombre y los datos obligatorios del paciente.';
    }

    if (error.status === 403) {
      return 'No tienes permiso para realizar esta operación.';
    }

    if (error.status === 404) {
      return 'El paciente ya no existe.';
    }

    return fallback;
  }
}