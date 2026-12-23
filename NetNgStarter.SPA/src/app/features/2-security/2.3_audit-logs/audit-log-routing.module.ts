import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { AuditLogMainComponent } from './main/2.3_audit-log-main.component';

const routes: Routes = [
  {
    path: '',
    component: AuditLogMainComponent,
    data: { titleKey: 'security.auditLogs.title' },
  },
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule],
})
export class AuditLogRoutingModule {}
