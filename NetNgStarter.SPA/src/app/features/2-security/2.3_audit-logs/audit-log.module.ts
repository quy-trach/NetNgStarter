import { NgModule } from '@angular/core';
import { SharedModule } from '../../../shared/shared.module';
import { AuditLogRoutingModule } from './audit-log-routing.module';
import { AuditLogMainComponent } from './main/2.3_audit-log-main.component';

@NgModule({
  declarations: [AuditLogMainComponent],
  imports: [SharedModule, AuditLogRoutingModule],
})
export class AuditLogModule {}
