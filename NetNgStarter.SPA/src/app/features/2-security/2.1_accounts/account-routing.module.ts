import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { PermissionGuard } from '../../../core/guards';
import { AccountAuthorizeFormComponent } from './form/2.1_account-authorize-form.component';
import { AccountFormComponent } from './form/2.1_account-form.component';
import { AccountMainComponent } from './main/2.1_account-main.component';

const routes: Routes = [
  { path: '', component: AccountMainComponent },
  { path: 'new', component: AccountFormComponent, canActivate: [PermissionGuard], data: { requiresAdmin: true } },
  { path: ':accountId/authorize', component: AccountAuthorizeFormComponent, canActivate: [PermissionGuard], data: { requiresAdmin: true } },
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule],
})
export class AccountRoutingModule {}
