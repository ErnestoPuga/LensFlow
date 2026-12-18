export type QuotationStatus =
  | 'Draft'
  | 'Sent'
  | 'Accepted'
  | 'Rejected'
  | 'Cancelled'
  | 'ConvertedToOrder';

export interface QuotationItem {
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

export interface Quotation {
  id: string;
  folio: string;

  opticalCustomerId: string;
  opticalCustomerCode: string;
  opticalCustomerTradeName: string;

  patientId: string | null;
  patientName: string | null;

  issueDate: string;
  validUntilDate: string;

  status: QuotationStatus;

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

  items: QuotationItem[];
}

export interface QuotationItemRequest {
  productId: string | null;
  itemCode: string | null;
  description: string;
  quantity: number;
  unitPrice: number;
  taxRate: number;
}

export interface CreateQuotationRequest {
  opticalCustomerId: string;
  patientId: string | null;
  issueDate: string;
  validUntilDate: string;
  notes: string | null;
  items: QuotationItemRequest[];
}

export interface UpdateQuotationRequest {
  opticalCustomerId: string;
  patientId: string | null;
  issueDate: string;
  validUntilDate: string;
  notes: string | null;
  items: QuotationItemRequest[];
}

export interface UpdateQuotationStatusRequest {
  status: QuotationStatus;
}