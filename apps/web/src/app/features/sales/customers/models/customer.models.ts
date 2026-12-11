export interface Customer {
  id: string;
  code: string;
  tradeName: string;
  legalName: string | null;
  taxId: string | null;
  contactName: string | null;
  phone: string | null;
  email: string | null;
  address: string | null;
  city: string | null;
  state: string | null;
  postalCode: string | null;
  isActive: boolean;
  createdAtUtc: string;
  updatedAtUtc: string | null;
}

export interface CreateCustomerRequest {
  code: string;
  tradeName: string;
  legalName: string | null;
  taxId: string | null;
  contactName: string | null;
  phone: string | null;
  email: string | null;
  address: string | null;
  city: string | null;
  state: string | null;
  postalCode: string | null;
}

export interface UpdateCustomerRequest
  extends CreateCustomerRequest {}

export interface UpdateCustomerStatusRequest {
  isActive: boolean;
}