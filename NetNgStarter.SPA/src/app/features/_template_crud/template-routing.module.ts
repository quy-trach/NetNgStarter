import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { TemplateMainComponent } from './main/template-main.component';
import { TemplateFormComponent } from './form/template-form.component';

const routes: Routes = [
  { path: '', component: TemplateMainComponent },
  { path: 'new', component: TemplateFormComponent, data: { mode: 'create' } },
  { path: ':id/view', component: TemplateFormComponent, data: { mode: 'view' } },
  { path: ':id/edit', component: TemplateFormComponent, data: { mode: 'edit' } },
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule],
})
export class TemplateRoutingModule {}
