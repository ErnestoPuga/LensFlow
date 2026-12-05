import { Routes } from '@angular/router';

import { authGuard } from './core/auth/auth.guard';

export const routes: Routes = [
  {
    path: 'login',
    title: 'Iniciar sesión | LensFlow',
    loadComponent: () =>
      import('./features/auth/login/login.component').then(
        (module) => module.LoginComponent,
      ),
  },
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./layout/authenticated-layout/authenticated-layout.component').then(
        (module) => module.AuthenticatedLayoutComponent,
      ),
    children: [
      {
        path: '',
        pathMatch: 'full',
        redirectTo: 'configuracion',
      },
      {
        path: 'configuracion',
        title: 'Configuración | LensFlow',
        loadComponent: () =>
          import('./features/dashboard/dashboard.component').then(
            (module) => module.DashboardComponent,
          ),
      },
      {
        path: 'configuracion/usuarios',
        title: 'Usuarios | LensFlow',
        data: {
          eyebrow: 'Seguridad y acceso',
          title: 'Usuarios',
          description:
            'Administra las cuentas que podrán operar dentro de LensFlow.',
          badge: 'US',
        },
        loadComponent: () =>
          import(
            './features/configuration/users/pages/users-page/users-page.component'
          ).then(
            (module) => module.UsersPageComponent,
          ),
      },
      {
        path: 'configuracion/roles',
        title: 'Roles y permisos | LensFlow',
        data: {
          eyebrow: 'Seguridad y acceso',
          title: 'Roles y permisos',
          description:
            'Define responsabilidades y permisos para cada perfil operativo.',
          badge: 'RP',
        },
        loadComponent: () =>
          import('./features/configuration/placeholder/placeholder.component').then(
            (module) => module.PlaceholderComponent,
          ),
      },
      {
        path: 'configuracion/sucursales',
        title: 'Sucursales | LensFlow',
        data: {
          eyebrow: 'Estructura operativa',
          title: 'Sucursales',
          description:
            'Organiza los centros de operación que forman parte de Lens Art.',
          badge: 'SU',
        },
        loadComponent: () =>
          import('./features/configuration/placeholder/placeholder.component').then(
            (module) => module.PlaceholderComponent,
          ),
      },
      {
        path: 'configuracion/almacenes',
        title: 'Almacenes | LensFlow',
        data: {
          eyebrow: 'Estructura operativa',
          title: 'Almacenes',
          description:
            'Configura los espacios de resguardo vinculados a cada sucursal.',
          badge: 'AL',
        },
        loadComponent: () =>
          import('./features/configuration/placeholder/placeholder.component').then(
            (module) => module.PlaceholderComponent,
          ),
      },
      {
        path: 'configuracion/general',
        title: 'Configuración general | LensFlow',
        data: {
          eyebrow: 'Preferencias del sistema',
          title: 'Configuración general',
          description:
            'Centraliza la identidad, localización y moneda de la organización.',
          badge: 'CG',
        },
        loadComponent: () =>
          import('./features/configuration/placeholder/placeholder.component').then(
            (module) => module.PlaceholderComponent,
          ),
      },
      {
        path: 'configuracion/auditoria',
        title: 'Auditoría | LensFlow',
        data: {
          eyebrow: 'Control y trazabilidad',
          title: 'Auditoría',
          description:
            'Consulta la trazabilidad de las operaciones críticas del sistema.',
          badge: 'AU',
        },
        loadComponent: () =>
          import('./features/configuration/placeholder/placeholder.component').then(
            (module) => module.PlaceholderComponent,
          ),
      },
    ],
  },
  {
    path: '**',
    redirectTo: 'configuracion',
  },
];
