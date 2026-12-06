export interface GeneralSettings {
  companyName: string;
  legalName: string | null;
  taxId: string | null;
  timeZone: string;
  currencyCode: string;
  locale: string;
  updatedAtUtc: string | null;
}

export interface UpdateGeneralSettingsRequest {
  companyName: string;
  legalName: string | null;
  taxId: string | null;
  timeZone: string;
  currencyCode: string;
  locale: string;
}