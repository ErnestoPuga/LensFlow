export type NavigationIconName =
  | 'settings'
  | 'sales'
  | 'production'
  | 'logistics'
  | 'purchases'
  | 'finance'
  | 'dashboard';

export interface NavigationItem {
  id: string;
  label: string;
  route?: string;
  requiredPermission?: string;
  enabled: boolean;
}

export interface NavigationModule {
  id: string;
  label: string;
  icon: NavigationIconName;
  routePrefix?: string;
  items: readonly NavigationItem[];
}

export interface NavigationContext {
  title: string;
  breadcrumbs: readonly string[];
}
