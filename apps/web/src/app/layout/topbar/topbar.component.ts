import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  output,
  signal,
} from '@angular/core';
import { Router } from '@angular/router';

import { AuthService } from '../../core/auth/auth.service';
import { NavigationService } from '../../core/navigation/navigation.service';

@Component({
  selector: 'lf-topbar',
  templateUrl: './topbar.component.html',
  styleUrl: './topbar.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TopbarComponent {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  readonly menuToggle = output<void>();
  readonly navigation = inject(NavigationService);
  readonly user = this.authService.currentUser;
  readonly loggingOut = signal(false);
  readonly initials = computed(() => {
    const user = this.user();

    return user
      ? `${user.firstName.at(0) ?? ''}${user.lastName.at(0) ?? ''}`.toUpperCase()
      : 'LF';
  });

  logout(): void {
    if (this.loggingOut()) {
      return;
    }

    this.loggingOut.set(true);
    this.authService.logout().subscribe({
      next: () => void this.router.navigate(['/login']),
      error: () => void this.router.navigate(['/login']),
    });
  }
}
