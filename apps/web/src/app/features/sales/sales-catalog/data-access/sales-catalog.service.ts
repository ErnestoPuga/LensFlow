import {
  inject,
  Injectable,
} from '@angular/core';

import {
  HttpClient,
  HttpParams,
} from '@angular/common/http';

import {
  Observable,
} from 'rxjs';

import {
  environment,
} from '../../../../../environments/environment';

import {
  SalesCatalogItem,
  SalesCatalogSelection,
} from '../models/sales-catalog.models';

@Injectable({
  providedIn: 'root',
})
export class SalesCatalogService {
  private readonly http =
    inject(HttpClient);

  private readonly baseUrl =
    `${environment.apiBaseUrl}/sales-catalog`;

  getTypes(): Observable<string[]> {
    return this.http.get<string[]>(
      `${this.baseUrl}/types`,
    );
  }

  getLensTypes(
    type: string,
  ): Observable<string[]> {
    const params =
      new HttpParams()
        .set('type', type);

    return this.http.get<string[]>(
      `${this.baseUrl}/lens-types`,
      { params },
    );
  }

  getMaterials(
    type: string,
    lensType: string,
  ): Observable<string[]> {
    const params =
      new HttpParams()
        .set('type', type)
        .set('lensType', lensType);

    return this.http.get<string[]>(
      `${this.baseUrl}/materials`,
      { params },
    );
  }

  getBrandLines(
    type: string,
    lensType: string,
    material: string,
  ): Observable<string[]> {
    const params =
      new HttpParams()
        .set('type', type)
        .set('lensType', lensType)
        .set('material', material);

    return this.http.get<string[]>(
      `${this.baseUrl}/brand-lines`,
      { params },
    );
  }

  getSubBrands(
    type: string,
    lensType: string,
    material: string,
    brandLine: string,
  ): Observable<string[]> {
    const params =
      new HttpParams()
        .set('type', type)
        .set('lensType', lensType)
        .set('material', material)
        .set('brandLine', brandLine);

    return this.http.get<string[]>(
      `${this.baseUrl}/sub-brands`,
      { params },
    );
  }

  getProducts(
    type: string,
    lensType: string,
    material: string,
    brandLine: string,
    subBrand: string,
  ): Observable<string[]> {
    const params =
      new HttpParams()
        .set('type', type)
        .set('lensType', lensType)
        .set('material', material)
        .set('brandLine', brandLine)
        .set('subBrand', subBrand);

    return this.http.get<string[]>(
      `${this.baseUrl}/products`,
      { params },
    );
  }

  getTreatments(
    type: string,
    lensType: string,
    material: string,
    brandLine: string,
    subBrand: string,
    product: string,
  ): Observable<string[]> {
    const params =
      new HttpParams()
        .set('type', type)
        .set('lensType', lensType)
        .set('material', material)
        .set('brandLine', brandLine)
        .set('subBrand', subBrand)
        .set('product', product);

    return this.http.get<string[]>(
      `${this.baseUrl}/treatments`,
      { params },
    );
  }

  getServices():
  Observable<SalesCatalogItem[]> {
  return this.http.get<
    SalesCatalogItem[]
  >(
    `${this.baseUrl}/services`,
  );
}

  resolve(
    selection: SalesCatalogSelection,
  ): Observable<SalesCatalogItem> {
    const params =
      new HttpParams()
        .set('type', selection.type)
        .set('lensType', selection.lensType)
        .set('material', selection.material)
        .set('brandLine', selection.brandLine)
        .set('subBrand', selection.subBrand)
        .set('product', selection.product)
        .set('treatment', selection.treatment);

    return this.http.get<SalesCatalogItem>(
      `${this.baseUrl}/resolve`,
      { params },
    );
  }
}