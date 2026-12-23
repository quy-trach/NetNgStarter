import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { PermissionGuard } from '../../../core/guards';
import { FunctionFormComponent } from './form/2.2_function-form.component';
import { FunctionMainComponent } from './main/2.2_function-main.component';

const routes: Routes = [
  { path: '', component: FunctionMainComponent },
  { path: 'new', component: FunctionFormComponent, canActivate: [PermissionGuard], data: { mode: 'create', requiresAdmin: true } },
  { path: ':functionId/view', component: FunctionFormComponent, canActivate: [PermissionGuard], data: { mode: 'view', requiresAdmin: true } },
  { path: ':functionId/edit', component: FunctionFormComponent, canActivate: [PermissionGuard], data: { mode: 'edit', requiresAdmin: true } },
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule],
})
export class FunctionRoutingModule {}
