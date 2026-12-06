import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  inject,
  signal,
} from '@angular/core';
import {
  FormBuilder,
  ReactiveFormsModule,
} from '@angular/forms';

import { AuditService } from '../../data-access/audit.service';
import { AuditLog } from '../../models/audit.models';

@Component({
  selector: 'lf-audit-page',
  imports: [ReactiveFormsModule],
  templateUrl: './audit-page.component.html',
  styleUrl: './audit-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuditPageComponent {
  private readonly auditService =
    inject(AuditService);

  private readonly formBuilder =
    inject(FormBuilder);

  readonly logs = signal<AuditLog[]>([]);

  readonly loading = signal(true);

  readonly error =
    signal<string | null>(null);

  readonly detailModalOpen =
    signal(false);

  readonly selectedLog =
    signal<AuditLog | null>(null);

  readonly filterForm =
    this.formBuilder.nonNullable.group({
      entityName: [''],
      userId: [''],
      take: [100],
    });

  constructor() {
    this.loadAudit();
  }

  loadAudit(): void {
    const filters =
      this.filterForm.getRawValue();

    this.loading.set(true);
    this.error.set(null);

    this.auditService
      .getAuditLogs({
        entityName:
          filters.entityName.trim() || undefined,

        userId:
          filters.userId.trim() || undefined,

        take:
          Number(filters.take) || 100,
      })
      .subscribe({
        next: (logs) => {
          this.logs.set(logs);
          this.loading.set(false);
        },

        error: (error: HttpErrorResponse) => {
          this.loading.set(false);

          if (error.status === 403) {
            this.error.set(
              'No tienes permiso para consultar la auditoría.',
            );
            return;
          }

          this.error.set(
            'No fue posible cargar los registros de auditoría.',
          );
        },
      });
  }

  clearFilters(): void {
    this.filterForm.reset({
      entityName: '',
      userId: '',
      take: 100,
    });

    this.loadAudit();
  }

  openDetail(log: AuditLog): void {
    this.selectedLog.set(log);
    this.detailModalOpen.set(true);
  }

  closeDetail(): void {
    this.detailModalOpen.set(false);
    this.selectedLog.set(null);
  }

  formatDate(value: string): string {
    return new Intl.DateTimeFormat(
      'es-MX',
      {
        dateStyle: 'medium',
        timeStyle: 'medium',
      },
    ).format(new Date(value));
  }

  formatJson(
    value: string | null,
  ): string {
    if (!value) {
      return 'Sin información';
    }

    try {
      return JSON.stringify(
        JSON.parse(value),
        null,
        2,
      );
    } catch {
      return value;
    }
  }

  actionLabel(action: string): string {
    const normalized =
      action.toLowerCase();

    if (
      normalized.includes('added') ||
      normalized.includes('create')
    ) {
      return 'Creación';
    }

    if (
      normalized.includes('modified') ||
      normalized.includes('update')
    ) {
      return 'Modificación';
    }

    if (
      normalized.includes('deleted') ||
      normalized.includes('delete')
    ) {
      return 'Eliminación';
    }

    return action;
  }

  actionClass(action: string): string {
    const normalized =
      action.toLowerCase();

    if (
      normalized.includes('added') ||
      normalized.includes('create')
    ) {
      return 'create';
    }

    if (
      normalized.includes('modified') ||
      normalized.includes('update')
    ) {
      return 'update';
    }

    if (
      normalized.includes('deleted') ||
      normalized.includes('delete')
    ) {
      return 'delete';
    }

    return 'other';
  }
}