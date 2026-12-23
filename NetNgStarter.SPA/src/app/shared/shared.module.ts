import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { LoadingSpinnerComponent } from './ui/loading-spinner/loading-spinner.component';
import { PaginationComponent } from './ui/pagination/pagination.component';
import { ToastHostComponent } from './ui/toast-host/toast-host.component';
import { ConfirmationDialogHostComponent } from './ui/confirmation-dialog-host/confirmation-dialog-host.component';
import { EmptyStateComponent } from './ui/empty-state/empty-state.component';
import { PageHeaderComponent } from './ui/page-header/page-header.component';
import { CustomSelectComponent } from './ui/custom-select/custom-select.component';
import { ModalComponent } from './ui/modal/modal.component';
import { CurrencyInputComponent } from './ui/currency-input/currency-input.component';
import { DatePickerComponent } from './ui/date-picker/date-picker.component';
import { ImageCropperModalComponent } from './ui/image-uploader/components/image-cropper-modal/image-cropper-modal.component';
import { ImageUploaderComponent } from './ui/image-uploader/image-uploader.component';
import {
  HasPermissionDirective,
  DisableIfNotPermittedDirective,
} from './directives/has-permission.directive';

const SHARED_COMPONENTS = [
  LoadingSpinnerComponent,
  PaginationComponent,
  ToastHostComponent,
  ConfirmationDialogHostComponent,
  EmptyStateComponent,
  PageHeaderComponent,
  CustomSelectComponent,
  ModalComponent,
  CurrencyInputComponent,
  DatePickerComponent,
  ImageCropperModalComponent,
  ImageUploaderComponent,
  HasPermissionDirective,
  DisableIfNotPermittedDirective,
];

const SHARED_MODULES = [
  CommonModule,
  FormsModule,
  RouterModule,
  TranslatePipe,
];

@NgModule({
  declarations: [
    ...SHARED_COMPONENTS,
  ],
  imports: [
    ...SHARED_MODULES,
  ],
  exports: [
    ...SHARED_MODULES,
    ...SHARED_COMPONENTS,
  ],
})
export class SharedModule {}
