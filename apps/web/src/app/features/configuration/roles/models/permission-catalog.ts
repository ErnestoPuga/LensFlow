import { AppPermissions } from '../../../../core/authorization/app-permissions';

export interface PermissionOption {
  value: string;
  label: string;
  description: string;
}

export interface PermissionGroup {
  label: string;
  permissions: PermissionOption[];
}

export const permissionGroups: PermissionGroup[] = [
  {
    label: 'Usuarios',
    permissions: [
      {
        value: AppPermissions.users.view,
        label: 'Consultar usuarios',
        description: 'Permite visualizar las cuentas registradas.',
      },
      {
        value: AppPermissions.users.manage,
        label: 'Administrar usuarios',
        description:
          'Permite crear, editar, activar y desactivar usuarios.',
      },
    ],
  },
  {
    label: 'Roles y permisos',
    permissions: [
      {
        value: AppPermissions.roles.view,
        label: 'Consultar roles',
        description: 'Permite visualizar roles y permisos.',
      },
      {
        value: AppPermissions.roles.manage,
        label: 'Administrar roles',
        description:
          'Permite crear roles y modificar sus permisos.',
      },
    ],
  },
  {
    label: 'Sucursales',
    permissions: [
      {
        value: AppPermissions.branches.view,
        label: 'Consultar sucursales',
        description: 'Permite visualizar las sucursales.',
      },
      {
        value: AppPermissions.branches.manage,
        label: 'Administrar sucursales',
        description:
          'Permite crear, editar y cambiar el estado de sucursales.',
      },
    ],
  },
  {
    label: 'Almacenes',
    permissions: [
      {
        value: AppPermissions.warehouses.view,
        label: 'Consultar almacenes',
        description: 'Permite visualizar los almacenes.',
      },
      {
        value: AppPermissions.warehouses.manage,
        label: 'Administrar almacenes',
        description:
          'Permite crear, editar y cambiar el estado de almacenes.',
      },
    ],
  },
  {
    label: 'Configuración general',
    permissions: [
      {
        value: AppPermissions.settings.view,
        label: 'Consultar configuración',
        description:
          'Permite consultar los parámetros generales del sistema.',
      },
      {
        value: AppPermissions.settings.manage,
        label: 'Administrar configuración',
        description:
          'Permite modificar los parámetros generales del sistema.',
      },
    ],
  },
  {
    label: 'Auditoría',
    permissions: [
      {
        value: AppPermissions.audit.view,
        label: 'Consultar auditoría',
        description:
          'Permite consultar el historial de actividad del sistema.',
      },
    ],
  },
  {
    label: 'Pedidos',
    permissions: [
      {
        value: AppPermissions.orders.view,
        label: 'Consultar pedidos',
        description: 'Permite visualizar los pedidos comerciales.',
      },
      {
        value: AppPermissions.orders.manage,
        label: 'Administrar pedidos',
        description:
          'Permite confirmar y cancelar pedidos, así como convertir cotizaciones aceptadas.',
      },
    ],
  },
  {
    label: 'Historial de ventas',
    permissions: [
      {
        value: AppPermissions.salesHistory.view,
        label: 'Consultar historial de ventas',
        description:
          'Permite consultar las operaciones comerciales históricas.',
      },
    ],
  },
];
