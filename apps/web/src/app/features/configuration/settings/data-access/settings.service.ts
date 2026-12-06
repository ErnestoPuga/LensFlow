import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environment';
import {
  GeneralSettings,
  UpdateGeneralSettingsRequest,
} from '../models/general-settings.models';

@Injectable({
  providedIn: 'root',
})
export class SettingsService {
  private readonly http = inject(HttpClient);

  private readonly settingsUrl =
    `${environment.apiBaseUrl}/settings`;

  getSettings(): Observable<GeneralSettings> {
    return this.http.get<GeneralSettings>(
      this.settingsUrl,
    );
  }

  updateSettings(
    request: UpdateGeneralSettingsRequest,
  ): Observable<GeneralSettings> {
    return this.http.put<GeneralSettings>(
      this.settingsUrl,
      request,
    );
  }
}