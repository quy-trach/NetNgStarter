import { NgModule } from '@angular/core';
import { SharedModule } from '../../../shared/shared.module';
import { AccountRoutingModule } from './account-routing.module';
import { AccountAuthorizeFormComponent } from './form/2.1_account-authorize-form.component';
import { AccountFormComponent } from './form/2.1_account-form.component';
import { AccountMainComponent } from './main/2.1_account-main.component';
import { AccountModalComponent } from './modal/2.1_account-modal.component';

@NgModule({
  declarations: [
    AccountFormComponent,
    AccountAuthorizeFormComponent,
    AccountMainComponent,
    AccountModalComponent,
  ],
  imports: [
    SharedModule,
    AccountRoutingModule,
  ],
})
export class AccountModule {}
