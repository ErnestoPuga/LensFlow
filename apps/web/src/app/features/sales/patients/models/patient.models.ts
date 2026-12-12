export interface Patient {
  id: string;
  opticalCustomerId: string;
  opticalCustomerCode: string;
  opticalCustomerTradeName: string;
  firstName: string;
  lastName: string;
  secondLastName: string | null;
  birthDate: string | null;
  phone: string | null;
  email: string | null;
  notes: string | null;
  isActive: boolean;
  createdAtUtc: string;
  updatedAtUtc: string | null;
}

export interface CreatePatientRequest {
  opticalCustomerId: string;
  firstName: string;
  lastName: string;
  secondLastName: string | null;
  birthDate: string | null;
  phone: string | null;
  email: string | null;
  notes: string | null;
}

export interface UpdatePatientRequest
  extends CreatePatientRequest {}

export interface UpdatePatientStatusRequest {
  isActive: boolean;
}