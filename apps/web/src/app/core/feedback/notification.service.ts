import { Injectable, signal } from '@angular/core';

export type NotificationKind = 'error' | 'info' | 'success';

export interface AppNotification {
  message: string;
  kind: NotificationKind;
}

@Injectable({ providedIn: 'root' })
export class NotificationService {
  private readonly notificationState = signal<AppNotification | null>(null);
  private dismissTimer: ReturnType<typeof setTimeout> | null = null;

  readonly notification = this.notificationState.asReadonly();

  show(message: string, kind: NotificationKind = 'info'): void {
    if (this.dismissTimer) {
      clearTimeout(this.dismissTimer);
    }

    this.notificationState.set({ message, kind });
    this.dismissTimer = setTimeout(() => this.dismiss(), 5500);
  }

  dismiss(): void {
    this.notificationState.set(null);

    if (this.dismissTimer) {
      clearTimeout(this.dismissTimer);
      this.dismissTimer = null;
    }
  }
}
