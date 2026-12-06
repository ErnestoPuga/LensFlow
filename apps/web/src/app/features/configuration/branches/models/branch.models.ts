export interface Branch {
  id: string;
  code: string;
  name: string;
  address: string | null;
  city: string | null;
  state: string | null;
  isActive: boolean;
  createdAtUtc: string;
  updatedAtUtc: string | null;
}

export interface CreateBranchRequest {
  code: string;
  name: string;
  address: string | null;
  city: string | null;
  state: string | null;
}

export interface UpdateBranchRequest {
  code: string;
  name: string;
  address: string | null;
  city: string | null;
  state: string | null;
}

export interface UpdateBranchStatusRequest {
  isActive: boolean;
}