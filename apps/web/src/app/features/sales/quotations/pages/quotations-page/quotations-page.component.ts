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

import {
  SalesCatalogItem,
  SalesCatalogSelection,
} from '../../../sales-catalog/models/sales-catalog.models';

import {
  SalesCatalogService,
} from '../../../sales-catalog/data-access/sales-catalog.service';

import {
  AppPermissions,
} from '../../../../../core/authorization/app-permissions';

import {
  AuthSessionStore,
} from '../../../../../core/auth/auth-session.store';

import {
  OrdersService,
} from '../../../orders/data-access/orders.service';


interface DraftQuotationItem {
  productId: string | null;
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

  private readonly ordersService =
    inject(OrdersService);

  private readonly session =
    inject(AuthSessionStore);

  private readonly customersService =
    inject(CustomersService);

  private readonly patientsService =
    inject(PatientsService);

  private readonly commercialConditionsService =
    inject(CommercialConditionsService);

private readonly salesCatalogService =
    inject(SalesCatalogService);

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

  readonly convertingToOrder =
    signal(false);

  readonly canManageOrders = computed(
    () =>
      this.session.user()?.permissions.includes(
        AppPermissions.orders.manage,
      ) ?? false,
  );


  readonly catalogTypes =
  signal<string[]>([]);

readonly catalogLensTypes =
  signal<string[]>([]);

readonly catalogMaterials =
  signal<string[]>([]);

readonly catalogBrandLines =
  signal<string[]>([]);

readonly catalogSubBrands =
  signal<string[]>([]);

readonly catalogProducts =
  signal<string[]>([]);

readonly catalogTreatments =
  signal<string[]>([]);

readonly resolvedCatalogItem =
  signal<SalesCatalogItem | null>(null);

readonly catalogLoading =
  signal(false);

readonly catalogError =
  signal<string | null>(null);

  readonly additionalServices =
  signal<SalesCatalogItem[]>([]);

selectedServiceId = '';

serviceQuantity = 1;

catalogQuantity = 1;

catalogSelection: SalesCatalogSelection = {
  type: '',
  lensType: '',
  material: '',
  brandLine: '',
  subBrand: '',
  product: '',
  treatment: '',
};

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
    this.loadCatalogTypes();
    this.loadAdditionalServices();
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

    this.items = [];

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
    if (
      this.sendingQuotation() ||
      this.convertingToOrder()
    ) {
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
    productId:
      item.productId,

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

  private loadCatalogTypes(): void {
    this.salesCatalogService
      .getTypes()
      .subscribe({
        next: values => {
          this.catalogTypes.set(values);
        },

        error: () => {
          this.catalogError.set(
            'No fue posible cargar el catálogo Lens Art.',
          );
        },
      });
  }

  private loadAdditionalServices(): void {
    this.salesCatalogService
      .getServices()
      .subscribe({
        next: services => {
          this.additionalServices.set(
            services,
          );
        },

        error: () => {
          this.catalogError.set(
            'No fue posible cargar los servicios de Lens Art.',
          );
        },
      });
  }

  selectedAdditionalService():
    SalesCatalogItem | undefined {
    if (!this.selectedServiceId) {
      return undefined;
    }

    return this.additionalServices()
      .find(service =>
        service.id ===
          this.selectedServiceId,
      );
  }

  addAdditionalService(): void {
    const service =
      this.selectedAdditionalService();

    if (!service) {
      return;
    }

    if (
      !this.serviceQuantity ||
      this.serviceQuantity <= 0
    ) {
      this.catalogError.set(
        'La cantidad del servicio debe ser mayor a cero.',
      );

      return;
    }

    this.items.push({
      productId:
        service.id,

      itemCode:
        `CAT-${String(
          service.sourceCatalogId,
        ).padStart(4, '0')}`,

      description:
        service.product,

      quantity:
        Number(
          this.serviceQuantity,
        ),

      unitPrice:
        service.salePriceBeforeTax,

      taxRate:
        service.taxRatePercent,
    });

    this.selectedServiceId = '';
    this.serviceQuantity = 1;

    this.catalogError.set(null);
  }

  onCatalogTypeChange(): void {
    this.catalogSelection.lensType = '';
    this.catalogSelection.material = '';
    this.catalogSelection.brandLine = '';
    this.catalogSelection.subBrand = '';
    this.catalogSelection.product = '';
    this.catalogSelection.treatment = '';

    this.catalogLensTypes.set([]);
    this.catalogMaterials.set([]);
    this.catalogBrandLines.set([]);
    this.catalogSubBrands.set([]);
    this.catalogProducts.set([]);
    this.catalogTreatments.set([]);

    this.resolvedCatalogItem.set(null);
    this.catalogError.set(null);

    if (!this.catalogSelection.type) {
      return;
    }

    this.catalogLoading.set(true);

    this.salesCatalogService
      .getLensTypes(
        this.catalogSelection.type,
      )
      .subscribe({
        next: values => {
          this.catalogLensTypes.set(values);
          this.catalogLoading.set(false);
        },

        error: () => {
          this.catalogLoading.set(false);
          this.setCatalogLoadError();
        },
      });
  }

  onCatalogLensTypeChange(): void {
    this.catalogSelection.material = '';
    this.catalogSelection.brandLine = '';
    this.catalogSelection.subBrand = '';
    this.catalogSelection.product = '';
    this.catalogSelection.treatment = '';

    this.catalogMaterials.set([]);
    this.catalogBrandLines.set([]);
    this.catalogSubBrands.set([]);
    this.catalogProducts.set([]);
    this.catalogTreatments.set([]);

    this.resolvedCatalogItem.set(null);

    if (
      !this.catalogSelection.type ||
      !this.catalogSelection.lensType
    ) {
      return;
    }

    this.catalogLoading.set(true);

    this.salesCatalogService
      .getMaterials(
        this.catalogSelection.type,
        this.catalogSelection.lensType,
      )
      .subscribe({
        next: values => {
          this.catalogMaterials.set(values);
          this.catalogLoading.set(false);
        },

        error: () => {
          this.catalogLoading.set(false);
          this.setCatalogLoadError();
        },
      });
  }

  onCatalogMaterialChange(): void {
    this.catalogSelection.brandLine = '';
    this.catalogSelection.subBrand = '';
    this.catalogSelection.product = '';
    this.catalogSelection.treatment = '';

    this.catalogBrandLines.set([]);
    this.catalogSubBrands.set([]);
    this.catalogProducts.set([]);
    this.catalogTreatments.set([]);

    this.resolvedCatalogItem.set(null);

    if (!this.catalogSelection.material) {
      return;
    }

    this.catalogLoading.set(true);

    this.salesCatalogService
      .getBrandLines(
        this.catalogSelection.type,
        this.catalogSelection.lensType,
        this.catalogSelection.material,
      )
      .subscribe({
        next: values => {
          this.catalogBrandLines.set(values);
          this.catalogLoading.set(false);
        },

        error: () => {
          this.catalogLoading.set(false);
          this.setCatalogLoadError();
        },
      });
  }

  onCatalogBrandLineChange(): void {
    this.catalogSelection.subBrand = '';
    this.catalogSelection.product = '';
    this.catalogSelection.treatment = '';

    this.catalogSubBrands.set([]);
    this.catalogProducts.set([]);
    this.catalogTreatments.set([]);

    this.resolvedCatalogItem.set(null);

    if (!this.catalogSelection.brandLine) {
      return;
    }

    this.catalogLoading.set(true);

    this.salesCatalogService
      .getSubBrands(
        this.catalogSelection.type,
        this.catalogSelection.lensType,
        this.catalogSelection.material,
        this.catalogSelection.brandLine,
      )
      .subscribe({
        next: values => {
          this.catalogSubBrands.set(values);
          this.catalogLoading.set(false);
        },

        error: () => {
          this.catalogLoading.set(false);
          this.setCatalogLoadError();
        },
      });
  }

  onCatalogSubBrandChange(): void {
    this.catalogSelection.product = '';
    this.catalogSelection.treatment = '';

    this.catalogProducts.set([]);
    this.catalogTreatments.set([]);

    this.resolvedCatalogItem.set(null);

    if (!this.catalogSelection.subBrand) {
      return;
    }

    this.catalogLoading.set(true);

    this.salesCatalogService
      .getProducts(
        this.catalogSelection.type,
        this.catalogSelection.lensType,
        this.catalogSelection.material,
        this.catalogSelection.brandLine,
        this.catalogSelection.subBrand,
      )
      .subscribe({
        next: values => {
          this.catalogProducts.set(values);
          this.catalogLoading.set(false);
        },

        error: () => {
          this.catalogLoading.set(false);
          this.setCatalogLoadError();
        },
      });
  }

  onCatalogProductChange(): void {
    this.catalogSelection.treatment = '';

    this.catalogTreatments.set([]);
    this.resolvedCatalogItem.set(null);

    if (!this.catalogSelection.product) {
      return;
    }

    this.catalogLoading.set(true);

    this.salesCatalogService
      .getTreatments(
        this.catalogSelection.type,
        this.catalogSelection.lensType,
        this.catalogSelection.material,
        this.catalogSelection.brandLine,
        this.catalogSelection.subBrand,
        this.catalogSelection.product,
      )
      .subscribe({
        next: values => {
          this.catalogTreatments.set(values);
          this.catalogLoading.set(false);
        },

        error: () => {
          this.catalogLoading.set(false);
          this.setCatalogLoadError();
        },
      });
  }

  onCatalogTreatmentChange(): void {
    this.resolvedCatalogItem.set(null);

    if (!this.catalogSelection.treatment) {
      return;
    }

    this.catalogLoading.set(true);
    this.catalogError.set(null);

    this.salesCatalogService
      .resolve(this.catalogSelection)
      .subscribe({
        next: item => {
          this.resolvedCatalogItem.set(item);
          this.catalogLoading.set(false);
        },

        error: () => {
          this.catalogLoading.set(false);

          this.catalogError.set(
            'No fue posible localizar la combinación seleccionada.',
          );
        },
      });
  }

  addCatalogItem(): void {
    const item =
      this.resolvedCatalogItem();

    if (!item) {
      return;
    }

    if (
      !this.catalogQuantity ||
      this.catalogQuantity <= 0
    ) {
      this.catalogError.set(
        'La cantidad debe ser mayor a cero.',
      );

      return;
    }

    this.items.push({
      productId:
        item.id,

      itemCode:
        `CAT-${String(
          item.sourceCatalogId,
        ).padStart(4, '0')}`,

      description:
        this.buildCatalogDescription(item),

      quantity:
        Number(this.catalogQuantity),

      unitPrice:
        item.salePriceBeforeTax,

      taxRate:
        item.taxRatePercent,
    });

    this.resetCatalogSelection();
  }

 buildCatalogDescription(
  item: SalesCatalogItem,
): string {
  if (
    item.type.toLocaleLowerCase(
      'es-MX',
    ) === 'servicio'
  ) {
    return item.product;
  }

  const ignoredValues =
    new Set([
      'n/a',
      'no aplica',
    ]);

  const values = [
    item.lensType,
    item.material,
    item.brandLine,
    item.subBrand,
    item.product,
    item.treatment,
  ]
    .filter(value =>
      value &&
      !ignoredValues.has(
        value.toLocaleLowerCase(
          'es-MX',
        ),
      ),
    );

  return Array
    .from(new Set(values))
    .join(' | ');
}

  private resetCatalogSelection(): void {
    this.catalogSelection = {
      type: '',
      lensType: '',
      material: '',
      brandLine: '',
      subBrand: '',
      product: '',
      treatment: '',
    };

    this.catalogLensTypes.set([]);
    this.catalogMaterials.set([]);
    this.catalogBrandLines.set([]);
    this.catalogSubBrands.set([]);
    this.catalogProducts.set([]);
    this.catalogTreatments.set([]);

    this.resolvedCatalogItem.set(null);

    this.catalogQuantity = 1;
    this.catalogError.set(null);
  }

  private setCatalogLoadError(): void {
    this.catalogError.set(
      'No fue posible cargar las opciones del catálogo.',
    );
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
            productId:
              item.productId,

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

  convertToOrder(): void {
    const quotation =
      this.selectedQuotation();

    if (
      !quotation ||
      quotation.status !== 'Accepted' ||
      !this.canManageOrders()
    ) {
      return;
    }

    const confirmed = window.confirm(
      `¿Deseas convertir la cotización ${quotation.folio} en pedido?`,
    );

    if (!confirmed) {
      return;
    }

    this.convertingToOrder.set(true);
    this.detailError.set(null);

    this.ordersService
      .createFromQuotation(quotation.id)
      .subscribe({
        next: order => {
          this.convertingToOrder.set(false);

          const converted = {
            ...quotation,
            status: 'ConvertedToOrder' as const,
            updatedAtUtc: new Date().toISOString(),
          };

          this.selectedQuotation.set(converted);
          this.quotations.update(quotations =>
            quotations.map(current =>
              current.id === quotation.id
                ? converted
                : current,
            ),
          );
          this.successMessage.set(
            `Pedido ${order.folio} creado correctamente.`,
          );
          this.loadQuotations();
        },
        error: error => {
          this.convertingToOrder.set(false);

          switch (error?.error?.code) {
            case 'QUOTATION_NOT_FOUND':
              this.detailError.set(
                'La cotización ya no existe.',
              );
              break;
            case 'QUOTATION_NOT_ACCEPTED':
              this.detailError.set(
                'Sólo una cotización aceptada puede convertirse en pedido.',
              );
              break;
            case 'QUOTATION_ALREADY_CONVERTED':
              this.detailError.set(
                'La cotización ya fue convertida en pedido.',
              );
              break;
            default:
              this.detailError.set(
                'No fue posible convertir la cotización en pedido.',
              );
          }
        },
      });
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
      productId: null,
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
