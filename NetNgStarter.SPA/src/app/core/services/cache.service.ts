import { Injectable } from '@angular/core';
import { S_2_1_AccountService } from './2-security/s_2_1_account.service';
import { S_2_2_FunctionService } from './2-security/s_2_2_function.service';
import { PermissionService } from './2-security/permission.service';

export interface IClearCache {
  clearParams: () => void;
  clearCache?: () => void;
}

@Injectable({
  providedIn: 'root',
})
export class CacheService {
  constructor(
    protected service_2_1: S_2_1_AccountService,
    protected service_2_2: S_2_2_FunctionService,
    protected permissionService: PermissionService,
  ) {}

  clearCache = () =>
    Object.values(this).forEach((x) => {
      if (!x || typeof x !== 'object') {
        return;
      }
      const cacheable = x as IClearCache;
      if (typeof cacheable.clearCache === 'function') {
        cacheable.clearCache();
      } else if (typeof cacheable.clearParams === 'function') {
        cacheable.clearParams();
      }
    });
}
