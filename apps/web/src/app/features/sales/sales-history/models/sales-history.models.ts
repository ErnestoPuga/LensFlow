import {
  Order,
  OrderOrigin,
  OrderStatus,
} from '../../orders/models/order.models';

export interface SalesHistoryEntry {
  orderId: string;
  orderFolio: string;
  date: string;
  origin: OrderOrigin;
  status: OrderStatus;
  opticalCustomerId: string;
  opticalCustomerCode: string;
  opticalCustomerTradeName: string;
  patientId: string | null;
  patientName: string | null;
  quotationId: string | null;
  quotationFolio: string | null;
  subtotal: number;
  discountAmount: number;
  taxAmount: number;
  total: number;
  creditEnabledApplied: boolean;
  creditDaysApplied: number;
  createdAtUtc: string;
  updatedAtUtc: string | null;
}

export interface SalesHistoryFilters {
  from?: string;
  to?: string;
  customerId?: string;
  patientId?: string;
  origin?: OrderOrigin | '';
  status?: OrderStatus | '';
  search?: string;
}

export type SalesHistoryDetail = Order;
