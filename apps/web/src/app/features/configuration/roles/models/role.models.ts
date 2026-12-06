export interface RoleListItem {
  id: string;
  name: string;
}

export interface CreateRoleRequest {
  name: string;
}

export interface RolePermissions {
  id: string;
  name: string;
  permissions: string[];
}

export interface UpdateRolePermissionsRequest {
  permissions: string[];
}