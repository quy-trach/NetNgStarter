import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { PermissionGuard } from '../../core/guards';

const routes: Routes = [
  {
    path: 'accounts',
    canActivate: [PermissionGuard],
    data: { requiresAdmin: true },
    loadChildren: () =>
      import('./2.1_accounts/account.module').then((m) => m.AccountModule),
  },
  {
    path: 'functions',
    canActivate: [PermissionGuard],
    data: { requiresAdmin: true },
    loadChildren: () =>
      import('./2.2_functions/function.module').then((m) => m.FunctionModule),
  },
  {
    path: 'audit-logs',
    canActivate: [PermissionGuard],
    data: { requiresAdmin: true },
    loadChildren: () =>
      import('./2.3_audit-logs/audit-log.module').then((m) => m.AuditLogModule),
  },
  {
    path: 'permissions',
    redirectTo: 'accounts',
    pathMatch: 'full',
  },
  {
    path: '',
    redirectTo: 'accounts',
    pathMatch: 'full',
  },
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule],
})
export class SecurityRoutingModule {}
