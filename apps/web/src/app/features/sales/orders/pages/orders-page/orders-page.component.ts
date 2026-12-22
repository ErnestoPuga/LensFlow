import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  signal,
} from '@angular/core';

import { AppPermissions } from '../../../../../core/authorization/app-permissions';
import { AuthSessionStore } from '../../../../../core/auth/auth-session.store';
import { OrdersService } from '../../data-access/orders.service';
import {
  Order,
  OrderOrigin,
  OrderStatus,
} from '../../models/order.models';

@Component({
  selector: 'app-orders-page',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './orders-page.component.html',
  styleUrl: './orders-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OrdersPageComponent {
  private readonly ordersService = inject(OrdersService);
  private readonly session = inject(AuthSessionStore);

  readonly orders = signal<Order[]>([]);
  readonly loading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);
  readonly searchTerm = signal('');
  readonly selectedOrder = signal<Order | null>(null);
  readonly detailLoading = signal(false);
  readonly detailError = signal<string | null>(null);
  readonly statusUpdating = signal(false);

  readonly canManage = computed(
    () =>
      this.session.user()?.permissions.includes(
        AppPermissions.orders.manage,
      ) ?? false,
  );

  readonly filteredOrders = computed(() => {
    const search = this.searchTerm().trim().toLocaleLowerCase('es-MX');

    if (!search) {
      return this.orders();
    }

    return this.orders().filter(order =>
      [
        order.folio,
        order.opticalCustomerCode,
        order.opticalCustomerTradeName,
        order.patientName ?? '',
        order.origin,
        this.originLabel(order.origin),
        order.status,
        this.statusLabel(order.status),
      ]
        .join(' ')
        .toLocaleLowerCase('es-MX')
        .includes(search),
    );
  });

  constructor() {
    this.loadOrders();
  }

  loadOrders(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.ordersService.getAll().subscribe({
      next: orders => {
        this.orders.set(orders);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.errorMessage.set(
          'No fue posible cargar los pedidos. Intenta nuevamente.',
        );
      },
    });
  }

  updateSearch(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.searchTerm.set(input.value);
  }

  openDetail(order: Order): void {
    this.selectedOrder.set(order);
    this.detailLoading.set(true);
    this.detailError.set(null);

    this.ordersService.getById(order.id).subscribe({
      next: detail => {
        this.selectedOrder.set(detail);
        this.detailLoading.set(false);
      },
      error: error => {
        this.detailLoading.set(false);
        this.detailError.set(
          error?.error?.code === 'ORDER_NOT_FOUND'
            ? 'El pedido ya no existe.'
            : 'No fue posible cargar el detalle del pedido.',
        );
      },
    });
  }

  closeDetail(): void {
    if (this.statusUpdating()) {
      return;
    }

    this.selectedOrder.set(null);
    this.detailError.set(null);
  }

  confirmOrder(): void {
    const order = this.selectedOrder();

    if (!order || order.status !== 'Draft' || !this.canManage()) {
      return;
    }

    if (!window.confirm(`¿Deseas confirmar el pedido ${order.folio}?`)) {
      return;
    }

    this.changeStatus(
      order,
      'Confirmed',
      `Pedido ${order.folio} confirmado correctamente.`,
    );
  }

  cancelOrder(): void {
    const order = this.selectedOrder();

    if (
      !order ||
      !this.canManage() ||
      (order.status !== 'Draft' && order.status !== 'Confirmed')
    ) {
      return;
    }

    if (!window.confirm(`¿Deseas cancelar el pedido ${order.folio}?`)) {
      return;
    }

    this.changeStatus(
      order,
      'Cancelled',
      `Pedido ${order.folio} cancelado.`,
    );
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

    return labels[status] ?? status;
  }

  originLabel(origin: OrderOrigin): string {
    return origin === 'Quotation'
      ? 'Cotización'
      : 'Venta directa';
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

    const datePart = value.split('T')[0];
    const [year, month, day] = datePart.split('-');
    return `${day}/${month}/${year}`;
  }

  private changeStatus(
    order: Order,
    status: OrderStatus,
    successMessage: string,
  ): void {
    this.statusUpdating.set(true);
    this.detailError.set(null);

    this.ordersService.updateStatus(order.id, status).subscribe({
      next: updated => {
        this.statusUpdating.set(false);
        this.selectedOrder.set(updated);
        this.orders.update(orders =>
          orders.map(current =>
            current.id === updated.id ? updated : current,
          ),
        );
        this.successMessage.set(successMessage);
      },
      error: error => {
        this.statusUpdating.set(false);

        switch (error?.error?.code) {
          case 'ORDER_NOT_FOUND':
            this.detailError.set('El pedido ya no existe.');
            break;
          case 'INVALID_STATUS_TRANSITION':
            this.detailError.set(
              'El cambio de estado no está permitido.',
            );
            break;
          default:
            this.detailError.set(
              'No fue posible actualizar el estado del pedido.',
            );
        }
      },
    });
  }
}
