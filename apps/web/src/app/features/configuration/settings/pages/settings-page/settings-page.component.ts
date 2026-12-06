import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  signal,
} from '@angular/core';
import {
  FormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';

import { AuthSessionStore } from '../../../../../core/auth/auth-session.store';
import { AppPermissions } from '../../../../../core/authorization/app-permissions';

import { SettingsService } from '../../data-access/settings.service';
import { GeneralSettings } from '../../models/general-settings.models';

@Component({
  selector: 'lf-settings-page',
  imports: [ReactiveFormsModule],
  templateUrl: './settings-page.component.html',
  styleUrl: './settings-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SettingsPageComponent {
  private readonly settingsService =
    inject(SettingsService);

  private readonly session =
    inject(AuthSessionStore);

  private readonly formBuilder =
    inject(FormBuilder);

  readonly settings =
    signal<GeneralSettings | null>(null);

  readonly loading = signal(true);
  readonly saving = signal(false);

  readonly error =
    signal<string | null>(null);

  readonly saveError =
    signal<string | null>(null);

  readonly successMessage =
    signal<string | null>(null);

  readonly editing = signal(false);

  readonly canManage = computed(
    () =>
      this.session
        .user()
        ?.permissions.includes(
          AppPermissions.settings.manage,
        ) ?? false,
  );

  readonly settingsForm =
    this.formBuilder.nonNullable.group({
      companyName: [
        '',
        Validators.required,
      ],

      legalName: [''],

      taxId: [''],

      timeZone: [
        'America/Mexico_City',
        Validators.required,
      ],

      currencyCode: [
        'MXN',
        Validators.required,
      ],

      locale: [
        'es-MX',
        Validators.required,
      ],
    });

  constructor() {
    this.settingsForm.disable();
    this.loadSettings();
  }

  loadSettings(): void {
    this.loading.set(true);
    this.error.set(null);

    this.settingsService
      .getSettings()
      .subscribe({
        next: (settings) => {
          this.settings.set(settings);

          this.settingsForm.reset({
            companyName:
              settings.companyName,

            legalName:
              settings.legalName ?? '',

            taxId:
              settings.taxId ?? '',

            timeZone:
              settings.timeZone,

            currencyCode:
              settings.currencyCode,

            locale:
              settings.locale,
          });

          if (!this.editing()) {
            this.settingsForm.disable();
          }

          this.loading.set(false);
        },

        error: (error: HttpErrorResponse) => {
          this.loading.set(false);

          if (error.status === 403) {
            this.error.set(
              'No tienes permiso para consultar la configuración general.',
            );
            return;
          }

          this.error.set(
            'No fue posible cargar la configuración general.',
          );
        },
      });
  }

  startEditing(): void {
    if (!this.canManage()) {
      return;
    }

    this.saveError.set(null);
    this.successMessage.set(null);

    this.editing.set(true);
    this.settingsForm.enable();
  }

  cancelEditing(): void {
    const settings =
      this.settings();

    if (this.saving()) {
      return;
    }

    if (settings) {
      this.settingsForm.reset({
        companyName:
          settings.companyName,

        legalName:
          settings.legalName ?? '',

        taxId:
          settings.taxId ?? '',

        timeZone:
          settings.timeZone,

        currencyCode:
          settings.currencyCode,

        locale:
          settings.locale,
      });
    }

    this.settingsForm.disable();
    this.editing.set(false);
    this.saveError.set(null);
  }

  saveSettings(): void {
    if (
      !this.canManage() ||
      this.settingsForm.invalid
    ) {
      this.settingsForm.markAllAsTouched();
      return;
    }

    const value =
      this.settingsForm.getRawValue();

    this.saving.set(true);
    this.saveError.set(null);
    this.successMessage.set(null);

    this.settingsService
      .updateSettings({
        companyName:
          value.companyName.trim(),

        legalName:
          value.legalName.trim() || null,

        taxId:
          value.taxId.trim() || null,

        timeZone:
          value.timeZone.trim(),

        currencyCode:
          value.currencyCode
            .trim()
            .toUpperCase(),

        locale:
          value.locale.trim(),
      })
      .subscribe({
        next: (settings) => {
          this.saving.set(false);
          this.settings.set(settings);

          this.settingsForm.reset({
            companyName:
              settings.companyName,

            legalName:
              settings.legalName ?? '',

            taxId:
              settings.taxId ?? '',

            timeZone:
              settings.timeZone,

            currencyCode:
              settings.currencyCode,

            locale:
              settings.locale,
          });

          this.settingsForm.disable();
          this.editing.set(false);

          this.successMessage.set(
            'La configuración general fue actualizada correctamente.',
          );
        },

        error: (error: HttpErrorResponse) => {
          this.saving.set(false);

          if (error.status === 400) {
            this.saveError.set(
              'Revisa la información capturada.',
            );
            return;
          }

          if (error.status === 403) {
            this.saveError.set(
              'No tienes permiso para modificar la configuración general.',
            );
            return;
          }

          this.saveError.set(
            'No fue posible guardar la configuración.',
          );
        },
      });
  }

  formatDate(value: string | null): string {
    if (!value) {
      return 'Sin actualizaciones registradas';
    }

    return new Intl.DateTimeFormat(
      'es-MX',
      {
        dateStyle: 'medium',
        timeStyle: 'short',
      },
    ).format(new Date(value));
  }
}