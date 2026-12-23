import { NgModule } from '@angular/core';
import { SharedModule } from '../../shared/shared.module';
import { TemplateRoutingModule } from './template-routing.module';
import { TemplateMainComponent } from './main/template-main.component';
import { TemplateFormComponent } from './form/template-form.component';

@NgModule({
  declarations: [
    TemplateMainComponent,
    TemplateFormComponent,
  ],
  imports: [
    SharedModule,
    TemplateRoutingModule,
  ],
})
export class TemplateModule {}
