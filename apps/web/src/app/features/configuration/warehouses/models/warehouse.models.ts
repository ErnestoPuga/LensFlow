export interface Warehouse {
  id: string;
  branchId: string;
  code: string;
  name: string;
  description: string | null;
  isActive: boolean;
  createdAtUtc: string;
  updatedAtUtc: string | null;
}

export interface CreateWarehouseRequest {
  branchId: string;
  code: string;
  name: string;
  description: string | null;
}

export interface UpdateWarehouseRequest {
  code: string;
  name: string;
  description: string | null;
}

export interface UpdateWarehouseStatusRequest {
  isActive: boolean;
}