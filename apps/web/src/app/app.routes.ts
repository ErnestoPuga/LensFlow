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
          import(
            './features/configuration/roles/pages/roles-page/roles-page.component'
          ).then(
            (module) => module.RolesPageComponent,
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
          import(
    './features/configuration/branches/pages/branches-page/branches-page.component'
  ).then(
            (module) => module.BranchesPageComponent,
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
          import('./features/configuration/warehouses/pages/warehouses-page/warehouses-page.component').then(
            (module) => module.WarehousesPageComponent,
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
          import('./features/configuration/settings/pages/settings-page/settings-page.component').then(
            (module) => module.SettingsPageComponent,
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
          import('./features/configuration/audit/pages/audit-page/audit-page.component').then(
            (module) => module.AuditPageComponent,
          ),
      },
      {
        path: 'ventas/cotizaciones',
        loadComponent: () =>
          import(
            './features/sales/quotations/pages/quotations-page/quotations-page.component'
          ).then(
            (m) => m.QuotationsPageComponent,
          ),
      },
      {
        path: 'ventas/pedidos',
        title: 'Pedidos | LensFlow',
        data: {
          eyebrow: 'Ventas',
          title: 'Pedidos',
          description:
            'Consulta y administra los pedidos comerciales de Lens Art.',
          badge: 'PE',
        },
        loadComponent: () =>
          import(
            './features/sales/orders/pages/orders-page/orders-page.component'
          ).then(
            (module) => module.OrdersPageComponent,
          ),
      },
      {
        path: 'ventas/capturar-venta',
        title: 'Capturar venta | LensFlow',
        data: {
          eyebrow: 'Ventas',
          title: 'Capturar venta',
          description:
            'Registra una venta directa sin generar una cotización previa.',
          badge: 'CV',
        },
        loadComponent: () =>
          import(
            './features/sales/direct-sale/pages/direct-sale-page/direct-sale-page.component'
          ).then(
            (module) => module.DirectSalePageComponent,
          ),
      },
      {
        path: 'ventas/clientes',
        title: 'Ópticas / clientes | LensFlow',
        data: {
          eyebrow: 'Ventas',
          title: 'Ópticas / clientes',
          description:
            'Administra las ópticas y clientes comerciales de Lens Art.',
          badge: 'OC',
        },
        loadComponent: () =>
          import(
            './features/sales/customers/pages/customers-page/customers-page.component'
          ).then(
            (module) =>
              module.CustomersPageComponent,
          ),
      },
      {
        path: 'ventas/pacientes',
        title: 'Pacientes | LensFlow',
        data: {
          eyebrow: 'Ventas',
          title: 'Pacientes',
          description:
            'Administra los pacientes asociados a las ópticas y clientes de Lens Art.',
          badge: 'PA',
        },
        loadComponent: () =>
          import(
            './features/sales/patients/pages/patients-page/patients-page.component'
          ).then(
            (module) =>
              module.PatientsPageComponent,
          ),
      },
      {
        path: 'ventas/condiciones-comerciales',
        title: 'Condiciones comerciales | LensFlow',
        data: {
          eyebrow: 'Ventas',
          title: 'Condiciones comerciales',
          description:
            'Administra descuentos, crédito y límites comerciales por óptica.',
          badge: 'CC',
        },
        loadComponent: () =>
          import(
            './features/sales/commercial-conditions/pages/commercial-conditions-page/commercial-conditions-page.component'
          ).then(
            (module) =>
              module.CommercialConditionsPageComponent,
          ),
      },
      {
        path: 'ventas/historial',
        title: 'Historial de ventas | LensFlow',
        data: {
          eyebrow: 'Ventas',
          title: 'Historial de ventas',
          description:
            'Consulta las operaciones comerciales registradas en LensFlow.',
          badge: 'HV',
        },
        loadComponent: () =>
          import(
            './features/sales/sales-history/pages/sales-history-page/sales-history-page.component'
          ).then(
            (module) => module.SalesHistoryPageComponent,
          ),
      },
    ],
  },
  {
    path: '**',
    redirectTo: 'configuracion',
  },
];
