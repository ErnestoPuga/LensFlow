import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  inject,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';

import { CommercialConditionsService } from '../../../commercial-conditions/data-access/commercial-conditions.service';
import { CommercialCondition } from '../../../commercial-conditions/models/commercial-condition.models';
import { CustomersService } from '../../../customers/data-access/customers.service';
import { Customer } from '../../../customers/models/customer.models';
import { OrdersService } from '../../../orders/data-access/orders.service';
import {
  CreateDirectSaleRequest,
  Order,
} from '../../../orders/models/order.models';
import { PatientsService } from '../../../patients/data-access/patients.service';
import { Patient } from '../../../patients/models/patient.models';
import { SalesCatalogService } from '../../../sales-catalog/data-access/sales-catalog.service';
import {
  SalesCatalogItem,
  SalesCatalogSelection,
} from '../../../sales-catalog/models/sales-catalog.models';

interface DirectSaleDraftItem {
  productId: string | null;
  itemCode: string;
  description: string;
  quantity: number;
  unitPrice: number;
  taxRate: number;
}

@Component({
  selector: 'app-direct-sale-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './direct-sale-page.component.html',
  styleUrl: './direct-sale-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DirectSalePageComponent {
  private readonly ordersService = inject(OrdersService);
  private readonly customersService = inject(CustomersService);
  private readonly patientsService = inject(PatientsService);
  private readonly commercialConditionsService =
    inject(CommercialConditionsService);
  private readonly salesCatalogService = inject(SalesCatalogService);

  readonly customers = signal<Customer[]>([]);
  readonly patients = signal<Patient[]>([]);
  readonly commercialConditions = signal<CommercialCondition[]>([]);
  readonly loadingReferenceData = signal(true);
  readonly referenceError = signal<string | null>(null);
  readonly saving = signal(false);
  readonly formError = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);
  readonly createdOrder = signal<Order | null>(null);

  readonly catalogTypes = signal<string[]>([]);
  readonly catalogLensTypes = signal<string[]>([]);
  readonly catalogMaterials = signal<string[]>([]);
  readonly catalogBrandLines = signal<string[]>([]);
  readonly catalogSubBrands = signal<string[]>([]);
  readonly catalogProducts = signal<string[]>([]);
  readonly catalogTreatments = signal<string[]>([]);
  readonly resolvedCatalogItem = signal<SalesCatalogItem | null>(null);
  readonly additionalServices = signal<SalesCatalogItem[]>([]);
  readonly catalogLoading = signal(false);
  readonly catalogError = signal<string | null>(null);

  form = this.emptyForm();
  items: DirectSaleDraftItem[] = [];
  selectedServiceId = '';
  serviceQuantity = 1;
  catalogQuantity = 1;
  catalogSelection: SalesCatalogSelection = this.emptyCatalogSelection();

  constructor() {
    this.loadReferenceData();
    this.loadCatalog();
  }

  availableCustomers(): Customer[] {
    return this.customers().filter(customer => customer.isActive);
  }

  availablePatients(): Patient[] {
    return this.patients().filter(patient =>
      patient.isActive &&
      patient.opticalCustomerId === this.form.opticalCustomerId,
    );
  }

  selectedCommercialCondition(): CommercialCondition | undefined {
    return this.commercialConditions().find(condition =>
      condition.isActive &&
      condition.opticalCustomerId === this.form.opticalCustomerId,
    );
  }

  onCustomerChange(): void {
    this.form.patientId = '';
  }

  selectedAdditionalService(): SalesCatalogItem | undefined {
    return this.additionalServices().find(
      service => service.id === this.selectedServiceId,
    );
  }

  addAdditionalService(): void {
    const service = this.selectedAdditionalService();

    if (!service || Number(this.serviceQuantity) <= 0) {
      this.catalogError.set(
        'La cantidad del servicio debe ser mayor a cero.',
      );
      return;
    }

    this.items.push(this.fromCatalogItem(
      service,
      Number(this.serviceQuantity),
    ));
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

    if (!this.catalogSelection.type) {
      return;
    }

    this.loadCatalogValues(
      this.salesCatalogService.getLensTypes(this.catalogSelection.type),
      values => this.catalogLensTypes.set(values),
    );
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

    if (!this.catalogSelection.lensType) {
      return;
    }

    this.loadCatalogValues(
      this.salesCatalogService.getMaterials(
        this.catalogSelection.type,
        this.catalogSelection.lensType,
      ),
      values => this.catalogMaterials.set(values),
    );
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

    this.loadCatalogValues(
      this.salesCatalogService.getBrandLines(
        this.catalogSelection.type,
        this.catalogSelection.lensType,
        this.catalogSelection.material,
      ),
      values => this.catalogBrandLines.set(values),
    );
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

    this.loadCatalogValues(
      this.salesCatalogService.getSubBrands(
        this.catalogSelection.type,
        this.catalogSelection.lensType,
        this.catalogSelection.material,
        this.catalogSelection.brandLine,
      ),
      values => this.catalogSubBrands.set(values),
    );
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

    this.loadCatalogValues(
      this.salesCatalogService.getProducts(
        this.catalogSelection.type,
        this.catalogSelection.lensType,
        this.catalogSelection.material,
        this.catalogSelection.brandLine,
        this.catalogSelection.subBrand,
      ),
      values => this.catalogProducts.set(values),
    );
  }

  onCatalogProductChange(): void {
    this.catalogSelection.treatment = '';
    this.catalogTreatments.set([]);
    this.resolvedCatalogItem.set(null);

    if (!this.catalogSelection.product) {
      return;
    }

    this.loadCatalogValues(
      this.salesCatalogService.getTreatments(
        this.catalogSelection.type,
        this.catalogSelection.lensType,
        this.catalogSelection.material,
        this.catalogSelection.brandLine,
        this.catalogSelection.subBrand,
        this.catalogSelection.product,
      ),
      values => this.catalogTreatments.set(values),
    );
  }

  onCatalogTreatmentChange(): void {
    this.resolvedCatalogItem.set(null);

    if (!this.catalogSelection.treatment) {
      return;
    }

    this.catalogLoading.set(true);
    this.catalogError.set(null);
    this.salesCatalogService.resolve(this.catalogSelection).subscribe({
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
    const item = this.resolvedCatalogItem();

    if (!item || Number(this.catalogQuantity) <= 0) {
      this.catalogError.set('La cantidad debe ser mayor a cero.');
      return;
    }

    this.items.push(this.fromCatalogItem(
      item,
      Number(this.catalogQuantity),
    ));
    this.resetCatalogSelection();
  }

  addManualItem(): void {
    this.items.push({
      productId: null,
      itemCode: '',
      description: '',
      quantity: 1,
      unitPrice: 0,
      taxRate: 16,
    });
  }

  removeItem(index: number): void {
    this.items.splice(index, 1);
  }

  confirmSale(): void {
    this.formError.set(null);
    this.successMessage.set(null);
    this.createdOrder.set(null);

    const validation = this.validateForm();
    if (validation) {
      this.formError.set(validation);
      return;
    }

    if (!window.confirm(
      '¿Deseas registrar esta venta? Se creará un pedido confirmado.',
    )) {
      return;
    }

    const request: CreateDirectSaleRequest = {
      opticalCustomerId: this.form.opticalCustomerId,
      patientId: this.form.patientId || null,
      orderDate: this.form.orderDate,
      notes: this.form.notes.trim() || null,
      items: this.items.map(item => ({
        productId: item.productId,
        itemCode: item.itemCode.trim() || null,
        description: item.description.trim(),
        quantity: Number(item.quantity),
        unitPrice: Number(item.unitPrice),
        taxRate: Number(item.taxRate),
      })),
    };

    this.saving.set(true);
    this.ordersService.createDirectSale(request).subscribe({
      next: order => {
        this.saving.set(false);
        this.createdOrder.set(order);
        this.successMessage.set(
          `Venta registrada. Se creó el pedido ${order.folio}.`,
        );
        this.resetForm();
      },
      error: error => {
        this.saving.set(false);
        this.formError.set(this.mapApiError(error?.error?.code));
      },
    });
  }

  previewSubtotal(): number {
    return this.roundMoney(this.items.reduce(
      (sum, item) => sum + this.roundMoney(
        Number(item.quantity || 0) * Number(item.unitPrice || 0),
      ),
      0,
    ));
  }

  previewDiscount(): number {
    const discount = this.selectedCommercialCondition()?.discountPercent ?? 0;
    return this.roundMoney(this.items.reduce((sum, item) => {
      const subtotal = this.roundMoney(
        Number(item.quantity || 0) * Number(item.unitPrice || 0),
      );
      return sum + this.roundMoney(subtotal * discount / 100);
    }, 0));
  }

  previewTax(): number {
    const discount = this.selectedCommercialCondition()?.discountPercent ?? 0;
    return this.roundMoney(this.items.reduce((sum, item) => {
      const subtotal = this.roundMoney(
        Number(item.quantity || 0) * Number(item.unitPrice || 0),
      );
      const itemDiscount = this.roundMoney(subtotal * discount / 100);
      const taxableBase = this.roundMoney(subtotal - itemDiscount);
      return sum + this.roundMoney(
        taxableBase * Number(item.taxRate || 0) / 100,
      );
    }, 0));
  }

  previewTotal(): number {
    return this.roundMoney(
      this.previewSubtotal() -
      this.previewDiscount() +
      this.previewTax(),
    );
  }

  itemPreviewTotal(item: DirectSaleDraftItem): number {
    const subtotal = this.roundMoney(
      Number(item.quantity || 0) * Number(item.unitPrice || 0),
    );
    const discount = this.selectedCommercialCondition()?.discountPercent ?? 0;
    const itemDiscount = this.roundMoney(subtotal * discount / 100);
    const base = this.roundMoney(subtotal - itemDiscount);
    return this.roundMoney(base + this.roundMoney(
      base * Number(item.taxRate || 0) / 100,
    ));
  }

  buildCatalogDescription(item: SalesCatalogItem): string {
    if (item.type.toLocaleLowerCase('es-MX') === 'servicio') {
      return item.product;
    }

    const ignored = new Set(['n/a', 'no aplica']);
    return Array.from(new Set([
      item.lensType,
      item.material,
      item.brandLine,
      item.subBrand,
      item.product,
      item.treatment,
    ].filter(value =>
      value && !ignored.has(value.toLocaleLowerCase('es-MX')),
    ))).join(' | ');
  }

  patientName(patient: Patient): string {
    return [
      patient.firstName,
      patient.lastName,
      patient.secondLastName,
    ].filter(Boolean).join(' ');
  }

  formatCurrency(value: number): string {
    return new Intl.NumberFormat('es-MX', {
      style: 'currency',
      currency: 'MXN',
    }).format(value);
  }

  catalogCode(sourceCatalogId: number): string {
    return `CAT-${String(sourceCatalogId).padStart(4, '0')}`;
  }

  loadReferenceData(): void {
    this.loadingReferenceData.set(true);
    forkJoin({
      customers: this.customersService.getCustomers(),
      patients: this.patientsService.getPatients(),
      conditions: this.commercialConditionsService.getConditions(),
    }).subscribe({
      next: result => {
        this.customers.set(result.customers);
        this.patients.set(result.patients);
        this.commercialConditions.set(result.conditions);
        this.loadingReferenceData.set(false);
      },
      error: () => {
        this.loadingReferenceData.set(false);
        this.referenceError.set(
          'No fue posible cargar clientes, pacientes y condiciones comerciales.',
        );
      },
    });
  }

  private loadCatalog(): void {
    forkJoin({
      types: this.salesCatalogService.getTypes(),
      services: this.salesCatalogService.getServices(),
    }).subscribe({
      next: result => {
        this.catalogTypes.set(result.types);
        this.additionalServices.set(result.services);
      },
      error: () => this.catalogError.set(
        'No fue posible cargar el catálogo Lens Art.',
      ),
    });
  }

  private loadCatalogValues(
    source: ReturnType<SalesCatalogService['getTypes']>,
    assign: (values: string[]) => void,
  ): void {
    this.catalogLoading.set(true);
    this.catalogError.set(null);
    source.subscribe({
      next: values => {
        assign(values);
        this.catalogLoading.set(false);
      },
      error: () => {
        this.catalogLoading.set(false);
        this.catalogError.set(
          'No fue posible cargar las opciones del catálogo.',
        );
      },
    });
  }

  private fromCatalogItem(
    item: SalesCatalogItem,
    quantity: number,
  ): DirectSaleDraftItem {
    return {
      productId: item.id,
      itemCode: `CAT-${String(item.sourceCatalogId).padStart(4, '0')}`,
      description: this.buildCatalogDescription(item),
      quantity,
      unitPrice: item.salePriceBeforeTax,
      taxRate: item.taxRatePercent,
    };
  }

  private resetCatalogSelection(): void {
    this.catalogSelection = this.emptyCatalogSelection();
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

  private resetForm(): void {
    this.form = this.emptyForm();
    this.items = [];
    this.selectedServiceId = '';
    this.serviceQuantity = 1;
    this.resetCatalogSelection();
  }

  private validateForm(): string | null {
    if (!this.form.opticalCustomerId) {
      return 'Selecciona una óptica o cliente.';
    }
    if (!this.form.orderDate) {
      return 'Captura la fecha de venta.';
    }
    if (this.items.length === 0) {
      return 'Agrega al menos un concepto.';
    }

    for (let index = 0; index < this.items.length; index++) {
      const item = this.items[index];
      if (!item.description.trim()) {
        return `Captura la descripción del concepto ${index + 1}.`;
      }
      if (Number(item.quantity) <= 0) {
        return `La cantidad del concepto ${index + 1} debe ser mayor a cero.`;
      }
      if (Number(item.unitPrice) < 0) {
        return `El precio del concepto ${index + 1} no puede ser negativo.`;
      }
      if (Number(item.taxRate) < 0 || Number(item.taxRate) > 100) {
        return `El IVA del concepto ${index + 1} debe estar entre 0 y 100.`;
      }
    }
    return null;
  }

  private mapApiError(code?: string): string {
    const messages: Record<string, string> = {
      CUSTOMER_NOT_FOUND: 'La óptica seleccionada ya no existe.',
      CUSTOMER_INACTIVE: 'La óptica seleccionada está inactiva.',
      PATIENT_NOT_FOUND: 'El paciente seleccionado ya no existe.',
      PATIENT_INACTIVE: 'El paciente seleccionado está inactivo.',
      PATIENT_CUSTOMER_MISMATCH:
        'El paciente no pertenece a la óptica seleccionada.',
      CATALOG_ITEM_NOT_FOUND:
        'Uno de los productos del catálogo ya no existe o está inactivo.',
      INVALID_ITEM_QUANTITY:
        'La cantidad de todos los conceptos debe ser mayor a cero.',
      INVALID_ITEM_PRICE:
        'El precio de los conceptos manuales no puede ser negativo.',
      INVALID_ITEM_TAX_RATE:
        'El IVA de los conceptos manuales debe estar entre 0 y 100.',
    };
    return code && messages[code]
      ? messages[code]
      : 'No fue posible registrar la venta.';
  }

  private emptyForm() {
    return {
      opticalCustomerId: '',
      patientId: '',
      orderDate: this.toDateInput(new Date()),
      notes: '',
    };
  }

  private emptyCatalogSelection(): SalesCatalogSelection {
    return {
      type: '',
      lensType: '',
      material: '',
      brandLine: '',
      subBrand: '',
      product: '',
      treatment: '',
    };
  }

  private roundMoney(value: number): number {
    return Math.round((value + Number.EPSILON) * 100) / 100;
  }

  private toDateInput(date: Date): string {
    const year = date.getFullYear();
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }
}
