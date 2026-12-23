import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { AuthGuard, PermissionGuard } from './core/guards';

const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadChildren: () =>
      import('./features/1-home/home.module').then((m) => m.HomeModule),
  },
  {
    path: 'security',
    canActivate: [AuthGuard, PermissionGuard],
    data: { requiresAdmin: true },
    loadChildren: () =>
      import('./features/2-security/security.module').then((m) => m.SecurityModule),
  },
  { path: '**', redirectTo: '' },
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule],
})
export class AppRoutingModule {}
