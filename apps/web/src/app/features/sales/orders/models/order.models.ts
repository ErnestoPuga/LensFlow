export type OrderOrigin =
  | 'Quotation'
  | 'DirectSale';

export type OrderStatus =
  | 'Draft'
  | 'Confirmed'
  | 'InProduction'
  | 'Ready'
  | 'Delivered'
  | 'Cancelled';

export interface OrderItem {
  id: string;
  productId: string | null;
  itemCode: string | null;
  description: string;
  quantity: number;
  unitPrice: number;
  taxRate: number;
  subtotal: number;
  taxAmount: number;
  total: number;
}

export interface Order {
  id: string;
  folio: string;
  quotationId: string | null;
  origin: OrderOrigin;
  opticalCustomerId: string;
  opticalCustomerCode: string;
  opticalCustomerTradeName: string;
  patientId: string | null;
  patientName: string | null;
  orderDate: string;
  status: OrderStatus;
  discountPercentApplied: number;
  creditEnabledApplied: boolean;
  creditDaysApplied: number;
  creditLimitApplied: number;
  subtotal: number;
  discountAmount: number;
  taxAmount: number;
  total: number;
  notes: string | null;
  createdAtUtc: string;
  updatedAtUtc: string | null;
  confirmedAtUtc: string | null;
  cancelledAtUtc: string | null;
  items: OrderItem[];
}

export interface UpdateOrderStatusRequest {
  status: OrderStatus;
}

export interface CreateDirectSaleItemRequest {
  productId: string | null;
  itemCode: string | null;
  description: string;
  quantity: number;
  unitPrice: number;
  taxRate: number;
}

export interface CreateDirectSaleRequest {
  opticalCustomerId: string;
  patientId: string | null;
  orderDate: string;
  notes: string | null;
  items: CreateDirectSaleItemRequest[];
}
