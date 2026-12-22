export const AppPermissions = {
  users: {
    view: 'Users.View',
    manage: 'Users.Manage',
  },
  roles: {
    view: 'Roles.View',
    manage: 'Roles.Manage',
  },
  branches: {
    view: 'Branches.View',
    manage: 'Branches.Manage',
  },
  warehouses: {
    view: 'Warehouses.View',
    manage: 'Warehouses.Manage',
  },
  settings: {
    view: 'Settings.View',
    manage: 'Settings.Manage',
  },
  audit: {
    view: 'Audit.View',
  },
  customers: {
    view: 'Customers.View',
    manage: 'Customers.Manage',
  },
  patients: {
    view: 'Patients.View',
    manage: 'Patients.Manage',
  },

  commercialConditions: {
  view: 'CommercialConditions.View',
  manage: 'CommercialConditions.Manage',
  },

  quotations: {
    view: 'Quotations.View',
    manage: 'Quotations.Manage',
  },

  orders: {
    view: 'Orders.View',
    manage: 'Orders.Manage',
  },

  salesHistory: {
    view: 'SalesHistory.View',
  },

} as const;

