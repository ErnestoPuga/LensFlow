import {
  ChangeDetectionStrategy,
  Component,
  inject,
} from '@angular/core';

import { NotificationService } from '../../core/feedback/notification.service';

@Component({
  selector: 'lf-notification',
  templateUrl: './notification.component.html',
  styleUrl: './notification.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotificationComponent {
  readonly notificationService = inject(NotificationService);
}
