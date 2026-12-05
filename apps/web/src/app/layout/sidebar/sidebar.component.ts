import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  output,
  signal,
} from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';

import { AuthService } from '../../core/auth/auth.service';
import { navigationModules } from '../../core/navigation/navigation.config';
import { NavigationService } from '../../core/navigation/navigation.service';
import { NavIconComponent } from '../../shared/nav-icon/nav-icon.component';

@Component({
  selector: 'lf-sidebar',
  imports: [NavIconComponent, RouterLink, RouterLinkActive],
  templateUrl: './sidebar.component.html',
  styleUrl: './sidebar.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SidebarComponent {
  private readonly authService = inject(AuthService);
  readonly navigation = inject(NavigationService);

  readonly navigate = output<void>();
  readonly openModuleId = signal<string | null>(
    this.navigation.currentModule()?.id ?? 'configuration',
  );
  readonly modules = computed(() => {
    const permissions = new Set(
      this.authService.currentUser()?.permissions ?? [],
    );

    return navigationModules
      .map((module) => ({
        ...module,
        items: module.items.filter(
          (item) =>
            !item.requiredPermission ||
            permissions.has(item.requiredPermission),
        ),
      }))
      .filter(
        (module) => module.id !== 'configuration' || module.items.length > 0,
      );
  });

  constructor() {
    effect(() => {
      const activeModule = this.navigation.currentModule();

      if (activeModule) {
        this.openModuleId.set(activeModule.id);
      }
    });
  }

  toggleModule(moduleId: string): void {
    this.openModuleId.update((current) =>
      current === moduleId ? null : moduleId,
    );
  }
}
