import { AppPermissions } from '../authorization/app-permissions';
import {
  NavigationContext,
  NavigationModule,
} from './navigation.model';

export const navigationModules: readonly NavigationModule[] = [
  {
    id: 'configuration',
    label: 'Configuración',
    icon: 'settings',
    routePrefix: '/configuracion',
    items: [
      {
        id: 'users',
        label: 'Usuarios',
        route: '/configuracion/usuarios',
        requiredPermission: AppPermissions.users.view,
        enabled: true,
      },
      {
        id: 'roles',
        label: 'Roles y permisos',
        route: '/configuracion/roles',
        requiredPermission: AppPermissions.roles.view,
        enabled: true,
      },
      {
        id: 'branches',
        label: 'Sucursales',
        route: '/configuracion/sucursales',
        requiredPermission: AppPermissions.branches.view,
        enabled: true,
      },
      {
        id: 'warehouses',
        label: 'Almacenes',
        route: '/configuracion/almacenes',
        requiredPermission: AppPermissions.warehouses.view,
        enabled: true,
      },
      {
        id: 'general-settings',
        label: 'Configuración',
        route: '/configuracion/general',
        requiredPermission: AppPermissions.settings.view,
        enabled: true,
      },
      {
        id: 'audit',
        label: 'Auditoría',
        route: '/configuracion/auditoria',
        requiredPermission: AppPermissions.audit.view,
        enabled: true,
      },
    ],
  },
  {
    id: 'sales',
    label: 'Ventas',
    icon: 'sales',
    routePrefix: '/ventas',
    items: [
      {
        id: 'quotes',
        label: 'Cotizaciones',
        route: '/ventas/cotizaciones',
        requiredPermission:
          AppPermissions.quotations.view,
        enabled: true,
      },

      {
        id: 'orders',
        label: 'Pedidos',
        route: '/ventas/pedidos',
        requiredPermission:
          AppPermissions.orders.view,
        enabled: true,
      },

      {
        id: 'capture',
        label: 'Capturar venta',
        route: '/ventas/capturar-venta',
        requiredPermission:
          AppPermissions.orders.manage,
        enabled: true,
      },

      {
        id: 'clients',
        label: 'Ópticas / clientes',
        route: '/ventas/clientes',
        requiredPermission:
          AppPermissions.customers.view,
        enabled: true,
      },

      {
        id: 'patients',
        label: 'Pacientes',
        route: '/ventas/pacientes',
        requiredPermission:
          AppPermissions.patients.view,
        enabled: true,
      },

      {
        id: 'commercial-terms',
        label: 'Condiciones comerciales',
        route: '/ventas/condiciones-comerciales',
        requiredPermission:
          AppPermissions.commercialConditions.view,
        enabled: true,
      },

      {
        id: 'history',
        label: 'Historial',
        route: '/ventas/historial',
        requiredPermission:
          AppPermissions.salesHistory.view,
        enabled: true,
      },
    ],
  },
  {
    id: 'production',
    label: 'Producción',
    icon: 'production',
    items: disabledItems([
      ['prescriptions', 'Recetas'],
      ['work-orders', 'Órdenes de trabajo'],
      ['production-flow', 'Producción'],
      ['incidents', 'Incidencias y merma'],
      ['quality-control', 'Control de calidad'],
      ['packing', 'Empaque'],
    ]),
  },
  {
    id: 'logistics',
    label: 'Logística',
    icon: 'logistics',
    items: disabledItems([
      ['routes', 'Rutas'],
      ['calendar', 'Calendario'],
      ['couriers', 'Servicio / repartidor'],
      ['delivery', 'Estados y evidencia de entrega'],
    ]),
  },
  {
    id: 'purchases',
    label: 'Compras',
    icon: 'purchases',
    items: disabledItems([
      ['products', 'Productos'],
      ['suppliers', 'Proveedores'],
      ['purchase-orders', 'Órdenes de compra'],
    ]),
  },
  {
    id: 'finance',
    label: 'Finanzas',
    icon: 'finance',
    items: disabledItems([
      ['accounts-receivable', 'CxC'],
      ['accounts-payable', 'CxP'],
      ['banks', 'Bancos y Cajas'],
    ]),
  },
  {
    id: 'dashboard',
    label: 'Dashboard',
    icon: 'dashboard',
    items: disabledItems([
      ['summary', 'Resumen general'],
      ['sales-dashboard', 'Ventas'],
      ['purchases-dashboard', 'Compras'],
    ]),
  },
];

export function resolveNavigationModule(
  url: string,
): NavigationModule | undefined {
  const path = normalizePath(url);

  return navigationModules.find(
    (module) =>
      module.routePrefix &&
      (path === module.routePrefix || path.startsWith(`${module.routePrefix}/`)),
  );
}

export function resolveNavigationContext(url: string): NavigationContext {
  const path = normalizePath(url);
  const module = resolveNavigationModule(path);
  const item = module?.items.find((candidate) => candidate.route === path);

  if (module && item) {
    return {
      title: item.label,
      breadcrumbs: ['Lens Art', module.label, item.label],
    };
  }

  if (module) {
    return {
      title: module.label,
      breadcrumbs: ['Lens Art', module.label],
    };
  }

  return {
    title: 'LensFlow',
    breadcrumbs: ['Lens Art'],
  };
}

function disabledItems(
  items: ReadonlyArray<readonly [string, string]>,
) {
  return items.map(([id, label]) => ({ id, label, enabled: false }));
}

function normalizePath(url: string): string {
  return url.split(/[?#]/, 1)[0].replace(/\/$/, '') || '/';
}
