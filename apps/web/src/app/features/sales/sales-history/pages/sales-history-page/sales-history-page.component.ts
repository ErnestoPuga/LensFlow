import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';

import {
  OrderOrigin,
  OrderStatus,
} from '../../../orders/models/order.models';
import { SalesHistoryService } from '../../data-access/sales-history.service';
import {
  SalesHistoryDetail,
  SalesHistoryEntry,
  SalesHistoryFilters,
} from '../../models/sales-history.models';

interface HistoryCustomerOption {
  id: string;
  code: string;
  name: string;
}

interface HistoryPatientOption {
  id: string;
  name: string;
  customerId: string;
}

@Component({
  selector: 'app-sales-history-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './sales-history-page.component.html',
  styleUrl: './sales-history-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SalesHistoryPageComponent {
  private readonly historyService = inject(SalesHistoryService);

  readonly entries = signal<SalesHistoryEntry[]>([]);
  readonly optionEntries = signal<SalesHistoryEntry[]>([]);
  readonly loading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly selectedEntry = signal<SalesHistoryEntry | null>(null);
  readonly selectedOrder = signal<SalesHistoryDetail | null>(null);
  readonly detailLoading = signal(false);
  readonly detailError = signal<string | null>(null);

  filters: SalesHistoryFilters = this.emptyFilters();

  readonly totalOperations = computed(() => this.entries().length);
  readonly totalSold = computed(() =>
    this.entries().reduce((sum, entry) => sum + entry.total, 0),
  );
  readonly quotationOperations = computed(() =>
    this.entries().filter(entry => entry.origin === 'Quotation').length,
  );
  readonly directOperations = computed(() =>
    this.entries().filter(entry => entry.origin === 'DirectSale').length,
  );

  readonly customerOptions = computed<HistoryCustomerOption[]>(() => {
    const options = new Map<string, HistoryCustomerOption>();
    for (const entry of this.optionEntries()) {
      options.set(entry.opticalCustomerId, {
        id: entry.opticalCustomerId,
        code: entry.opticalCustomerCode,
        name: entry.opticalCustomerTradeName,
      });
    }
    return Array.from(options.values()).sort((a, b) =>
      a.name.localeCompare(b.name, 'es-MX'),
    );
  });

  patientOptions(): HistoryPatientOption[] {
    const options = new Map<string, HistoryPatientOption>();
    for (const entry of this.optionEntries()) {
      if (
        entry.patientId &&
        entry.patientName &&
        (!this.filters.customerId ||
          entry.opticalCustomerId === this.filters.customerId)
      ) {
        options.set(entry.patientId, {
          id: entry.patientId,
          name: entry.patientName,
          customerId: entry.opticalCustomerId,
        });
      }
    }
    return Array.from(options.values()).sort((a, b) =>
      a.name.localeCompare(b.name, 'es-MX'),
    );
  }

  constructor() {
    this.loadHistory(true);
  }

  applyFilters(): void {
    this.loadHistory(false);
  }

  clearFilters(): void {
    this.filters = this.emptyFilters();
    this.loadHistory(true);
  }

  onCustomerChange(): void {
    this.filters.patientId = '';
  }

  refresh(): void {
    this.loadHistory(this.isEmptyFilter());
  }

  openDetail(entry: SalesHistoryEntry): void {
    this.selectedEntry.set(entry);
    this.detailLoading.set(true);
    this.detailError.set(null);
    this.selectedOrder.set(null);

    this.historyService.getById(entry.orderId).subscribe({
      next: order => {
        this.selectedOrder.set(order);
        this.detailLoading.set(false);
      },
      error: error => {
        this.detailLoading.set(false);
        this.detailError.set(
          error?.error?.code === 'ORDER_NOT_FOUND'
            ? 'La operación ya no existe.'
            : 'No fue posible cargar el detalle de la operación.',
        );
      },
    });
  }

  closeDetail(): void {
    this.selectedEntry.set(null);
    this.selectedOrder.set(null);
    this.detailError.set(null);
  }

  originLabel(origin: OrderOrigin): string {
    return origin === 'Quotation' ? 'Cotización' : 'Venta directa';
  }

  statusLabel(status: OrderStatus): string {
    const labels: Record<OrderStatus, string> = {
      Draft: 'Borrador',
      Confirmed: 'Confirmado',
      InProduction: 'En producción',
      Ready: 'Listo',
      Delivered: 'Entregado',
      Cancelled: 'Cancelado',
    };
    return labels[status];
  }

  formatCurrency(value: number): string {
    return new Intl.NumberFormat('es-MX', {
      style: 'currency',
      currency: 'MXN',
    }).format(value);
  }

  formatDate(value: string | null): string {
    if (!value) {
      return '—';
    }
    const [year, month, day] = value.split('T')[0].split('-');
    return `${day}/${month}/${year}`;
  }

  private loadHistory(refreshOptions: boolean): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.historyService.getHistory(this.filters).subscribe({
      next: entries => {
        this.entries.set(entries);
        if (refreshOptions) {
          this.optionEntries.set(entries);
        }
        this.loading.set(false);
      },
      error: error => {
        this.loading.set(false);
        this.errorMessage.set(this.mapApiError(error?.error?.code));
      },
    });
  }

  private mapApiError(code?: string): string {
    switch (code) {
      case 'INVALID_DATE_RANGE':
        return 'La fecha inicial no puede ser posterior a la fecha final.';
      case 'INVALID_ORDER_ORIGIN':
        return 'El origen seleccionado no es válido.';
      case 'INVALID_ORDER_STATUS':
        return 'El estado seleccionado no es válido.';
      default:
        return 'No fue posible cargar el historial de ventas.';
    }
  }

  private isEmptyFilter(): boolean {
    return !Object.values(this.filters).some(Boolean);
  }

  private emptyFilters(): SalesHistoryFilters {
    return {
      from: '',
      to: '',
      customerId: '',
      patientId: '',
      origin: '',
      status: '',
      search: '',
    };
  }
}
