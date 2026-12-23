import { NgModule } from '@angular/core';
import { SharedModule } from '../../../shared/shared.module';
import { FunctionRoutingModule } from './function-routing.module';
import { FunctionFormComponent } from './form/2.2_function-form.component';
import { FunctionMainComponent } from './main/2.2_function-main.component';

@NgModule({
  declarations: [
    FunctionFormComponent,
    FunctionMainComponent,
  ],
  imports: [
    SharedModule,
    FunctionRoutingModule,
  ],
})
export class FunctionModule {}
