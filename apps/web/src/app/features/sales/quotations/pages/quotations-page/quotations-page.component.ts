import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  signal,
} from '@angular/core';

import {
  CommonModule,
} from '@angular/common';

import {
  FormsModule,
} from '@angular/forms';

import {
  forkJoin,
} from 'rxjs';

import {
  Customer,
} from '../../../customers/models/customer.models';

import {
  CustomersService,
} from '../../../customers/data-access/customers.service';

import {
  Patient,
} from '../../../patients/models/patient.models';

import {
  PatientsService,
} from '../../../patients/data-access/patients.service';

import {
  CommercialCondition,
} from '../../../commercial-conditions/models/commercial-condition.models';

import {
  CommercialConditionsService,
} from '../../../commercial-conditions/data-access/commercial-conditions.service';

import {
  CreateQuotationRequest,
  Quotation,
  QuotationStatus,
  UpdateQuotationRequest,
} from '../../models/quotation.models';

import {
  QuotationsService,
} from '../../data-access/quotations.service';

interface DraftQuotationItem {
  itemCode: string;
  description: string;
  quantity: number;
  unitPrice: number;
  taxRate: number;
}

@Component({
  selector: 'app-quotations-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
  ],
  templateUrl:
    './quotations-page.component.html',
  styleUrl:
    './quotations-page.component.scss',
  changeDetection:
    ChangeDetectionStrategy.OnPush,
})
export class QuotationsPageComponent {
  private readonly quotationsService =
    inject(QuotationsService);

  private readonly customersService =
    inject(CustomersService);

  private readonly patientsService =
    inject(PatientsService);

  private readonly commercialConditionsService =
    inject(CommercialConditionsService);

  readonly quotations =
    signal<Quotation[]>([]);

  readonly customers =
    signal<Customer[]>([]);

  readonly patients =
    signal<Patient[]>([]);

  readonly commercialConditions =
    signal<CommercialCondition[]>([]);

  readonly loading =
    signal(false);

  readonly saving =
    signal(false);

  readonly sendingQuotation =
    signal(false);

  readonly errorMessage =
    signal<string | null>(null);

  readonly formError =
    signal<string | null>(null);

  readonly successMessage =
    signal<string | null>(null);

  readonly searchTerm =
    signal('');

  readonly showCreateModal =
    signal(false);

  readonly editingQuotation =
    signal<Quotation | null>(null);

  readonly isEditing = computed(
    () => this.editingQuotation() !== null,
  );

  readonly selectedQuotation =
    signal<Quotation | null>(null);

  readonly detailError =
    signal<string | null>(null);

  readonly statusUpdating =
    signal(false);

  form = {
    opticalCustomerId: '',
    patientId: '',
    issueDate: '',
    validUntilDate: '',
    notes: '',
  };

  items: DraftQuotationItem[] = [];

  readonly filteredQuotations =
    computed(() => {
      const term =
        this.searchTerm()
          .trim()
          .toLocaleLowerCase('es-MX');

      if (!term) {
        return this.quotations();
      }

      return this.quotations()
        .filter(quotation =>
          [
            quotation.folio,
            quotation.opticalCustomerCode,
            quotation.opticalCustomerTradeName,
            quotation.patientName,
            quotation.status,
          ]
            .some(value =>
              value
                ?.toLocaleLowerCase('es-MX')
                .includes(term),
            ),
        );
    });

  constructor() {
    this.loadQuotations();
    this.loadReferenceData();
  }

  loadQuotations(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.quotationsService
      .getAll()
      .subscribe({
        next: quotations => {
          this.quotations.set(
            quotations,
          );

          this.loading.set(false);
        },

        error: () => {
          this.errorMessage.set(
            'No fue posible cargar las cotizaciones.',
          );

          this.loading.set(false);
        },
      });
  }

  private loadReferenceData(): void {
    forkJoin({
      customers:
        this.customersService.getCustomers(),

      patients:
        this.patientsService.getPatients(),

      commercialConditions:
        this.commercialConditionsService.getConditions(),
    })
      .subscribe({
        next: result => {
          this.customers.set(
            result.customers,
          );

          this.patients.set(
            result.patients,
          );

          this.commercialConditions.set(
            result.commercialConditions,
          );
        },

        error: () => {
          this.errorMessage.set(
            'No fue posible cargar los datos necesarios para cotizaciones.',
          );
        },
      });
  }

  openCreateModal(): void {
    this.editingQuotation.set(null);
    const today =
      this.toDateInput(
        new Date(),
      );

    const validUntil =
      new Date();

    validUntil.setDate(
      validUntil.getDate() + 15,
    );

    this.form = {
      opticalCustomerId: '',
      patientId: '',
      issueDate: today,
      validUntilDate:
        this.toDateInput(validUntil),
      notes: '',
    };

    this.items = [
      this.createEmptyItem(),
    ];

    this.formError.set(null);
    this.successMessage.set(null);

    this.showCreateModal.set(true);
  }

  openDetail(
    quotation: Quotation,
  ): void {
    this.detailError.set(null);
    this.selectedQuotation.set(quotation);
  }

  closeDetail(): void {
    if (this.sendingQuotation()) {
      return;
    }

    this.selectedQuotation.set(null);
    this.detailError.set(null);
  }

  openEditModal(
    quotation: Quotation,
  ): void {
    if (
      quotation.status !== 'Draft'
    ) {
      return;
    }

    this.editingQuotation.set(
      quotation,
    );

    this.form = {
      opticalCustomerId:
        quotation.opticalCustomerId,

      patientId:
        quotation.patientId ?? '',

      issueDate:
        quotation.issueDate,

      validUntilDate:
        quotation.validUntilDate,

      notes:
        quotation.notes ?? '',
    };

    this.items =
      quotation.items.map(item => ({
        itemCode:
          item.itemCode ?? '',

        description:
          item.description,

        quantity:
          item.quantity,

        unitPrice:
          item.unitPrice,

        taxRate:
          item.taxRate,
      }));

    this.formError.set(null);

    this.selectedQuotation.set(null);
    this.detailError.set(null);

    this.showCreateModal.set(true);
  }

  closeCreateModal(): void {
    if (this.saving()) {
      return;
    }

    this.showCreateModal.set(false);
    this.editingQuotation.set(null);
    this.formError.set(null);
  }

  onCustomerChange(): void {
    this.form.patientId = '';
  }

  availableCustomers(): Customer[] {
    return this.customers()
      .filter(customer =>
        customer.isActive,
      );
  }

  availablePatients(): Patient[] {
    if (!this.form.opticalCustomerId) {
      return [];
    }

    return this.patients()
      .filter(patient =>
        patient.isActive &&
        patient.opticalCustomerId ===
          this.form.opticalCustomerId,
      );
  }

  selectedCommercialCondition():
    CommercialCondition | undefined {
    if (!this.form.opticalCustomerId) {
      return undefined;
    }

    return this.commercialConditions()
      .find(condition =>
        condition.isActive &&
        condition.opticalCustomerId ===
          this.form.opticalCustomerId,
      );
  }

  effectiveDiscountPercent(): number {
    const quotation =
      this.editingQuotation();

    if (
      quotation &&
      this.form.opticalCustomerId ===
        quotation.opticalCustomerId
    ) {
      return quotation
        .discountPercentApplied;
    }

    return (
      this.selectedCommercialCondition()
        ?.discountPercent ?? 0
    );
  }

  effectiveCreditEnabled(): boolean {
    const quotation =
      this.editingQuotation();

    if (
      quotation &&
      this.form.opticalCustomerId ===
        quotation.opticalCustomerId
    ) {
      return quotation
        .creditEnabledApplied;
    }

    return (
      this.selectedCommercialCondition()
        ?.creditEnabled ?? false
    );
  }

  effectiveCreditDays(): number {
    const quotation =
      this.editingQuotation();

    if (
      quotation &&
      this.form.opticalCustomerId ===
        quotation.opticalCustomerId
    ) {
      return quotation
        .creditDaysApplied;
    }

    return (
      this.selectedCommercialCondition()
        ?.creditDays ?? 0
    );
  }

  effectiveCreditLimit(): number {
    const quotation =
      this.editingQuotation();

    if (
      quotation &&
      this.form.opticalCustomerId ===
        quotation.opticalCustomerId
    ) {
      return quotation
        .creditLimitApplied;
    }

    return (
      this.selectedCommercialCondition()
        ?.creditLimit ?? 0
    );
  }

  hasCommercialPreview(): boolean {
    const quotation =
      this.editingQuotation();

    if (
      quotation &&
      this.form.opticalCustomerId ===
        quotation.opticalCustomerId
    ) {
      return true;
    }

    return !!this
      .selectedCommercialCondition();
  }

  addItem(): void {
    this.items.push(
      this.createEmptyItem(),
    );
  }

  removeItem(
    index: number,
  ): void {
    if (this.items.length <= 1) {
      return;
    }

    this.items.splice(
      index,
      1,
    );
  }

  saveQuotation(): void {
    this.formError.set(null);

    const validationError =
      this.validateForm();

    if (validationError) {
      this.formError.set(
        validationError,
      );

      return;
    }

    const request:
      CreateQuotationRequest |
      UpdateQuotationRequest = {
        opticalCustomerId:
          this.form.opticalCustomerId,

        patientId:
          this.form.patientId ||
          null,

        issueDate:
          this.form.issueDate,

        validUntilDate:
          this.form.validUntilDate,

        notes:
          this.form.notes.trim() ||
          null,

        items:
          this.items.map(item => ({
            itemCode:
              item.itemCode.trim() ||
              null,

            description:
              item.description.trim(),

            quantity:
              Number(item.quantity),

            unitPrice:
              Number(item.unitPrice),

            taxRate:
              Number(item.taxRate),
          })),
      };

    this.saving.set(true);

    const quotation =
      this.editingQuotation();

    const operation$ =
      quotation
        ? this.quotationsService
            .update(
              quotation.id,
              request,
            )
        : this.quotationsService
            .create(request);

    operation$.subscribe({
      next: saved => {
        this.saving.set(false);

        this.showCreateModal.set(
          false,
        );

        this.editingQuotation.set(
          null,
        );

        this.successMessage.set(
          quotation
            ? `Cotización ${saved.folio} actualizada correctamente.`
            : `Cotización ${saved.folio} creada correctamente.`,
        );

        this.loadQuotations();
      },

      error: error => {
        this.saving.set(false);

        const code =
          error?.error?.code;

        this.formError.set(
          this.mapApiError(code),
        );
      },
    });
  }

  sendQuotation(): void {
  const quotation =
    this.selectedQuotation();

  if (
    !quotation ||
    quotation.status !== 'Draft'
  ) {
    return;
  }

  this.changeQuotationStatus(
    quotation,
    'Sent',
    `Cotización ${quotation.folio} marcada como enviada.`,
  );
}

  acceptQuotation(): void {
    const quotation =
      this.selectedQuotation();

    if (
      !quotation ||
      quotation.status !== 'Sent'
    ) {
      return;
    }

    const confirmed =
      window.confirm(
        `¿Deseas marcar la cotización ${quotation.folio} como aceptada?`,
      );

    if (!confirmed) {
      return;
    }

    this.changeQuotationStatus(
      quotation,
      'Accepted',
      `Cotización ${quotation.folio} aceptada correctamente.`,
    );
  }

  rejectQuotation(): void {
    const quotation =
      this.selectedQuotation();

    if (
      !quotation ||
      quotation.status !== 'Sent'
    ) {
      return;
    }

    const confirmed =
      window.confirm(
        `¿Deseas marcar la cotización ${quotation.folio} como rechazada?`,
      );

    if (!confirmed) {
      return;
    }

    this.changeQuotationStatus(
      quotation,
      'Rejected',
      `Cotización ${quotation.folio} rechazada.`,
    );
  }

  cancelQuotation(): void {
    const quotation =
      this.selectedQuotation();

    if (!quotation) {
      return;
    }

    if (
      quotation.status !== 'Draft' &&
      quotation.status !== 'Sent' &&
      quotation.status !== 'Accepted'
    ) {
      return;
    }

    const confirmed =
      window.confirm(
        `¿Deseas cancelar la cotización ${quotation.folio}? Esta acción cambiará su estado a Cancelada.`,
      );

    if (!confirmed) {
      return;
    }

    this.changeQuotationStatus(
      quotation,
      'Cancelled',
      `Cotización ${quotation.folio} cancelada.`,
    );
  }

  previewSubtotal(): number {
    return this.roundMoney(
      this.items.reduce(
        (sum, item) =>
          sum +
          this.roundMoney(
            Number(item.quantity || 0) *
            Number(item.unitPrice || 0),
          ),
        0,
      ),
    );
  }

  previewDiscount(): number {
    const discountPercent =
      this.effectiveDiscountPercent();

    return this.roundMoney(
      this.items.reduce(
        (sum, item) => {
          const subtotal =
            this.roundMoney(
              Number(item.quantity || 0) *
              Number(item.unitPrice || 0),
            );

          const discount =
            this.roundMoney(
              subtotal *
              discountPercent /
              100,
            );

          return sum + discount;
        },
        0,
      ),
    );
  }

  previewTax(): number {
    const discountPercent =
      this.effectiveDiscountPercent();

    return this.roundMoney(
      this.items.reduce(
        (sum, item) => {
          const subtotal =
            this.roundMoney(
              Number(item.quantity || 0) *
              Number(item.unitPrice || 0),
            );

          const discount =
            this.roundMoney(
              subtotal *
              discountPercent /
              100,
            );

          const taxableBase =
            this.roundMoney(
              subtotal - discount,
            );

          const tax =
            this.roundMoney(
              taxableBase *
              Number(item.taxRate || 0) /
              100,
            );

          return sum + tax;
        },
        0,
      ),
    );
  }

  previewTotal(): number {
    return this.roundMoney(
      this.previewSubtotal() -
      this.previewDiscount() +
      this.previewTax(),
    );
  }

  updateSearch(
    event: Event,
  ): void {
    const input =
      event.target as HTMLInputElement;

    this.searchTerm.set(
      input.value,
    );
  }

  clearSearch(): void {
    this.searchTerm.set('');
  }

  statusLabel(
    status: QuotationStatus,
  ): string {
    switch (status) {
      case 'Draft':
        return 'Borrador';

      case 'Sent':
        return 'Enviada';

      case 'Accepted':
        return 'Aceptada';

      case 'Rejected':
        return 'Rechazada';

      case 'Cancelled':
        return 'Cancelada';

      case 'ConvertedToOrder':
        return 'Convertida a pedido';

      default:
        return status;
    }
  }

  statusClass(
    status: QuotationStatus,
  ): string {
    switch (status) {
      case 'Draft':
        return 'status-draft';

      case 'Sent':
        return 'status-sent';

      case 'Accepted':
        return 'status-accepted';

      case 'Rejected':
        return 'status-rejected';

      case 'Cancelled':
        return 'status-cancelled';

      case 'ConvertedToOrder':
        return 'status-converted';

      default:
        return '';
    }
  }

  formatCurrency(
    value: number,
  ): string {
    return new Intl.NumberFormat(
      'es-MX',
      {
        style: 'currency',
        currency: 'MXN',
      },
    ).format(value);
  }

  formatDate(
    value: string,
  ): string {
    if (!value) {
      return '—';
    }

    const [
      year,
      month,
      day,
    ] = value.split('-');

    return `${day}/${month}/${year}`;
  }

  patientName(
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

  private changeQuotationStatus(
    quotation: Quotation,
    status: QuotationStatus,
    successMessage: string,
  ): void {
    this.statusUpdating.set(true);
    this.detailError.set(null);

    this.quotationsService
      .updateStatus(
        quotation.id,
        status,
      )
      .subscribe({
        next: updated => {
          this.statusUpdating.set(false);

          this.selectedQuotation.set(
            updated,
          );

          this.successMessage.set(
            successMessage,
          );

          this.loadQuotations();
        },

        error: error => {
          this.statusUpdating.set(false);

          const code =
            error?.error?.code;

          switch (code) {
            case 'QUOTATION_NOT_FOUND':
              this.detailError.set(
                'La cotización ya no existe.',
              );
              break;

            case 'INVALID_STATUS_TRANSITION':
              this.detailError.set(
                'El cambio de estado ya no está permitido.',
              );
              break;

            case 'INVALID_QUOTATION_STATUS':
              this.detailError.set(
                'El estado solicitado no es válido.',
              );
              break;

            default:
              this.detailError.set(
                'No fue posible actualizar el estado de la cotización.',
              );
              break;
          }
        },
      });
  }

  private createEmptyItem():
    DraftQuotationItem {
    return {
      itemCode: '',
      description: '',
      quantity: 1,
      unitPrice: 0,
      taxRate: 16,
    };
  }

  private validateForm():
    string | null {
    if (!this.form.opticalCustomerId) {
      return 'Selecciona una óptica o cliente.';
    }

    if (!this.form.issueDate) {
      return 'Captura la fecha de la cotización.';
    }

    if (!this.form.validUntilDate) {
      return 'Captura la fecha de vigencia.';
    }

    if (
      this.form.validUntilDate <
      this.form.issueDate
    ) {
      return 'La vigencia no puede ser anterior a la fecha de emisión.';
    }

    if (this.items.length === 0) {
      return 'Agrega al menos un concepto.';
    }

    for (
      let index = 0;
      index < this.items.length;
      index++
    ) {
      const item =
        this.items[index];

      if (
        !item.description.trim()
      ) {
        return `Captura la descripción del concepto ${index + 1}.`;
      }

      if (
        Number(item.quantity) <= 0
      ) {
        return `La cantidad del concepto ${index + 1} debe ser mayor a cero.`;
      }

      if (
        Number(item.unitPrice) < 0
      ) {
        return `El precio del concepto ${index + 1} no puede ser negativo.`;
      }

      if (
        Number(item.taxRate) < 0 ||
        Number(item.taxRate) > 100
      ) {
        return `El IVA del concepto ${index + 1} debe estar entre 0 y 100.`;
      }
    }

    return null;
  }

  private mapApiError(
    code?: string,
  ): string {
    switch (code) {
      case 'QUOTATION_NOT_FOUND':
        return 'La cotización ya no existe.';

      case 'QUOTATION_NOT_EDITABLE':
        return 'La cotización ya no puede editarse porque dejó de estar en borrador.';

      case 'CUSTOMER_NOT_FOUND':
        return 'La óptica seleccionada ya no existe.';

      case 'CUSTOMER_INACTIVE':
        return 'La óptica seleccionada está inactiva.';

      case 'PATIENT_NOT_FOUND':
        return 'El paciente seleccionado ya no existe.';

      case 'PATIENT_INACTIVE':
        return 'El paciente seleccionado está inactivo.';

      case 'PATIENT_CUSTOMER_MISMATCH':
        return 'El paciente no pertenece a la óptica seleccionada.';

      case 'INVALID_VALID_UNTIL_DATE':
        return 'La fecha de vigencia no es válida.';

      case 'QUOTATION_ITEMS_REQUIRED':
        return 'Agrega al menos un concepto.';

      default:
        return 'No fue posible guardar la cotización.';
    }
  }

  private roundMoney(
    value: number,
  ): number {
    return Math.round(
      (value + Number.EPSILON) *
      100,
    ) / 100;
  }

  private toDateInput(
    date: Date,
  ): string {
    const year =
      date.getFullYear();

    const month =
      String(
        date.getMonth() + 1,
      ).padStart(2, '0');

    const day =
      String(
        date.getDate(),
      ).padStart(2, '0');

    return `${year}-${month}-${day}`;
  }
}