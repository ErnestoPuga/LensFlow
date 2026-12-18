export interface SalesCatalogItem {
  id: string;
  sourceCatalogId: number;

  originalCategory: string;
  selectionComplete: string;

  type: string;
  lensType: string;
  material: string;
  brandLine: string;
  subBrand: string;
  product: string;
  treatment: string;

  salePriceBeforeTax: number;
  taxRatePercent: number;
  salePriceWithTax: number;

  unitNote: string;
  sourcePage: number | null;

  isActive: boolean;
}

export interface SalesCatalogSelection {
  type: string;
  lensType: string;
  material: string;
  brandLine: string;
  subBrand: string;
  product: string;
  treatment: string;
}