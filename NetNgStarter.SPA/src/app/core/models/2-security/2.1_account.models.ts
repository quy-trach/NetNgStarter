export interface AccountSummary {
  appUserId: number;
  username: string;
  displayName: string;
  isActive: boolean;
  roles: string[];
}

export interface AccountDetail {
  appUserId: number;
  username: string;
  displayName: string;
  isActive: boolean;
  roleIds: number[];
  roleNames: string[];
  createdAt: string;
  createdBy?: string | null;
  updatedAt?: string | null;
  updatedBy?: string | null;
}

export interface AccountRole {
  roleId: number;
  roleCode: string;
  roleName: string;
}

export interface CreateAccountRequest {
  username: string;
  displayName: string;
  password: string;
  roleIds: number[];
}

export interface UpdateAccountRequest {
  displayName: string;
  isActive: boolean;
  roleIds: number[];
  newPassword?: string | null;
}

export interface UserFunctionPermissionItem {
  functionId: number;
  parentFunctionId: number;
  functionCode: string;
  nameVi: string;
  nameEn: string;
  route: string | null;
  icon: string | null;
  displayOrder: number;
  canView: boolean;
}

export interface UserModulePermissionNode {
  functionId: number;
  functionCode: string;
  nameVi: string;
  nameEn: string;
  icon: string | null;
  displayOrder: number;
  canView: boolean;
  features: UserFunctionPermissionItem[];
  isAllSelected?: boolean;
  isIndeterminate?: boolean;
  isExpanded?: boolean;
}

export interface UserAuthorizationData {
  appUserId: number;
  username: string;
  displayName: string;
  actions: string[];
  modules: UserModulePermissionNode[];
  isSystemAdmin?: boolean;
}

export interface AuthorizeUserRequest {
  functionIds: number[];
  actions?: string[];
}
