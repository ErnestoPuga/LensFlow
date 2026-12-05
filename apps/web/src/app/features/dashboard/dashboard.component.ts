import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
} from '@angular/core';
import { RouterLink } from '@angular/router';

import { AuthService } from '../../core/auth/auth.service';
import { navigationModules } from '../../core/navigation/navigation.config';

@Component({
  selector: 'lf-dashboard',
  imports: [RouterLink],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DashboardComponent {
  private readonly authService = inject(AuthService);

  readonly user = this.authService.currentUser;
  readonly sections = computed(() => {
    const permissions = new Set(this.user()?.permissions ?? []);
    const configuration = navigationModules.find(
      (module) => module.id === 'configuration',
    );

    return (configuration?.items ?? [])
      .filter(
        (item) =>
          item.route &&
          (!item.requiredPermission || permissions.has(item.requiredPermission)),
      )
      .map((item) => ({
        badge: sectionMetadata[item.id].badge,
        title: item.label,
        description: sectionMetadata[item.id].description,
        path: item.route!,
      }));
  });
}

const sectionMetadata: Record<
  string,
  { badge: string; description: string }
> = {
  users: { badge: 'US', description: 'Cuentas, estado y datos de acceso.' },
  roles: { badge: 'RP', description: 'Perfiles y alcance de operación.' },
  branches: { badge: 'SU', description: 'Centros de operación de Lens Art.' },
  warehouses: {
    badge: 'AL',
    description: 'Ubicaciones vinculadas a sucursales.',
  },
  'general-settings': {
    badge: 'CG',
    description: 'Identidad y preferencias globales.',
  },
  audit: { badge: 'AU', description: 'Trazabilidad de acciones críticas.' },
};
