export interface CommercialCondition {
  id: string;
  opticalCustomerId: string;
  opticalCustomerCode: string;
  opticalCustomerTradeName: string;
  discountPercent: number;
  creditEnabled: boolean;
  creditDays: number;
  creditLimit: number;
  notes: string | null;
  isActive: boolean;
  createdAtUtc: string;
  updatedAtUtc: string | null;
}

export interface CreateCommercialConditionRequest {
  opticalCustomerId: string;
  discountPercent: number;
  creditEnabled: boolean;
  creditDays: number;
  creditLimit: number;
  notes: string | null;
}

export interface UpdateCommercialConditionRequest {
  discountPercent: number;
  creditEnabled: boolean;
  creditDays: number;
  creditLimit: number;
  notes: string | null;
}

export interface UpdateCommercialConditionStatusRequest {
  isActive: boolean;
}