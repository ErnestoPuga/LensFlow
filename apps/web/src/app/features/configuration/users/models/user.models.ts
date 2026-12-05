export interface UserListItem {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  isActive: boolean;
}

export interface UserDetails {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  isActive: boolean;
  emailConfirmed: boolean;
  createdAtUtc: string;
  roles: string[];
}

export interface CreateUserRequest {
  email: string;
  firstName: string;
  lastName: string;
  password: string;
}

export interface UpdateUserRequest {
  email: string;
  firstName: string;
  lastName: string;
}

export interface UpdateUserStatusRequest {
  isActive: boolean;
}

export interface UserRoleItem {
  id: string;
  name: string;
}

export interface UserRoles {
  userId: string;
  email: string;
  roles: UserRoleItem[];
}

export interface UpdateUserRolesRequest {
  roleIds: string[];
}

export interface RoleListItem {
  id: string;
  name: string;
}