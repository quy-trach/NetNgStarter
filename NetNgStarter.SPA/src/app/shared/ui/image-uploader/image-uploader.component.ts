import {
  ChangeDetectorRef,
  Component,
  ElementRef,
  EventEmitter,
  HostListener,
  Input,
  OnChanges,
  OnDestroy,
  Output,
  SimpleChanges,
  ViewChild,
  inject,
} from '@angular/core';
import { resolveImageUrl } from '../../../core/api-config';
import { ToastNotificationService } from '../../../core/feedback/toast-notification.service';

@Component({
  selector: 'app-image-uploader',
  templateUrl: './image-uploader.component.html',
  styleUrl: './image-uploader.component.scss',
  standalone: false,
})
export class ImageUploaderComponent implements OnChanges, OnDestroy {
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly toast = inject(ToastNotificationService);

  @Input() value: string | null | undefined = null;
  @Input() label = '';
  @Input() icon = 'bi-card-image';
  @Input() helperText = '';
  @Input() aspectRatio = 1.586; // Standard card ratio (85.6 / 53.98)
  @Input() maxFileSize = 10 * 1024 * 1024; // 10MB
  @Input() acceptedTypes = ['image/jpeg', 'image/png', 'image/webp'];
  @Input() cropperTitleKey = 'imageCropper.title';
  @Input() folder = 'general';
  @Input() disabled = false;

  @Output() valueChange = new EventEmitter<string | null>();
  @Output() blobChange = new EventEmitter<Blob | null>();

  @ViewChild('fileInput') fileInputRef?: ElementRef<HTMLInputElement>;
  @ViewChild('uploadContainer') uploadContainerRef?: ElementRef<HTMLDivElement>;

  // Staged locally cropped image
  stagedBlob: Blob | null = null;
  stagedPreviewUrl: string | null = null;

  // Raw original object URL for instant re-cropping without quality loss
  private rawObjectUrl: string | null = null;
  private tempCropperObjectUrl: string | null = null;

  // Cropper & Lightbox states
  cropperOpen = false;
  cropperImageSource: string | null = null;
  lightboxOpen = false;
  isDragOver = false;
  justCropped = false;
  private cropHighlightTimer: ReturnType<typeof setTimeout> | null = null;

  readonly resolveImageUrl = resolveImageUrl;

  get displayUrl(): string | null {
    if (this.stagedPreviewUrl) return this.stagedPreviewUrl;
    if (this.value) return this.resolveImageUrl(this.value);
    return null;
  }

  get isStaged(): boolean {
    return !!this.stagedBlob;
  }

  get isUploaded(): boolean {
    return !this.stagedBlob && !!this.value;
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['value'] && !this.stagedBlob) {
      this.cdr.markForCheck();
    }
  }

  ngOnDestroy(): void {
    if (this.cropHighlightTimer) {
      clearTimeout(this.cropHighlightTimer);
      this.cropHighlightTimer = null;
    }
    this.cleanupUrls();
  }

  @HostListener('window:paste', ['$event'])
  onPaste(event: ClipboardEvent): void {
    if (this.disabled) return;
    const activeEl = document.activeElement;
    if (
      activeEl instanceof HTMLInputElement ||
      activeEl instanceof HTMLTextAreaElement ||
      activeEl?.getAttribute('contenteditable') === 'true'
    ) {
      return;
    }

    const container = this.uploadContainerRef?.nativeElement;
    const isInside = container && (container.matches(':hover') || container.contains(activeEl));
    if (!isInside && !this.cropperOpen) {
      return;
    }

    const items = event.clipboardData?.items;
    if (!items) return;

    for (let i = 0; i < items.length; i++) {
      const item = items[i];
      if (item.type.startsWith('image/')) {
        const file = item.getAsFile();
        if (file) {
          event.preventDefault();
          this.processFile(file);
          break;
        }
      }
    }
  }

  onFileSelected(event: Event): void {
    if (this.disabled) return;
    const input = event.target as HTMLInputElement;
    if (!input.files || input.files.length === 0) return;
    const file = input.files[0];
    this.processFile(file);
    input.value = '';
  }

  onDragOver(event: DragEvent): void {
    if (this.disabled) return;
    event.preventDefault();
    if (event.dataTransfer) {
      event.dataTransfer.dropEffect = 'copy';
    }
    this.isDragOver = true;
  }

  onDragLeave(event: DragEvent): void {
    event.preventDefault();
    this.isDragOver = false;
  }

  onFileDrop(event: DragEvent): void {
    if (this.disabled) return;
    event.preventDefault();
    this.isDragOver = false;
    if (!event.dataTransfer?.files || event.dataTransfer.files.length === 0) return;
    const file = event.dataTransfer.files[0];
    if (file.type.startsWith('image/')) {
      this.processFile(file);
    } else {
      this.toast.error('imageUploader.messages.invalidFormat');
    }
  }

  private processFile(file: File): void {
    if (!this.acceptedTypes.includes(file.type)) {
      this.toast.error('imageUploader.messages.invalidFormat');
      return;
    }

    if (file.size > this.maxFileSize) {
      this.toast.error('imageUploader.messages.fileTooLarge');
      return;
    }

    if (this.tempCropperObjectUrl) {
      URL.revokeObjectURL(this.tempCropperObjectUrl);
    }
    this.tempCropperObjectUrl = URL.createObjectURL(file);

    if (this.rawObjectUrl) {
      URL.revokeObjectURL(this.rawObjectUrl);
    }
    this.rawObjectUrl = this.tempCropperObjectUrl;

    this.cropperImageSource = this.tempCropperObjectUrl;
    this.cropperOpen = true;
    this.cdr.detectChanges();
  }

  reopenCropper(event?: Event): void {
    event?.stopPropagation();
    if (this.disabled) return;
    const source = this.rawObjectUrl || this.displayUrl;
    if (!source) return;

    this.cropperImageSource = source;
    this.cropperOpen = true;
    this.cdr.detectChanges();
  }

  closeCropper(): void {
    this.cropperOpen = false;
    this.cropperImageSource = null;
    this.cdr.detectChanges();
  }

  onCropperLoadError(): void {
    this.toast.error('imageUploader.messages.cropFailed');
    this.closeCropper();
  }

  onCropped(blob: Blob): void {
    if (this.stagedPreviewUrl) {
      URL.revokeObjectURL(this.stagedPreviewUrl);
    }
    this.stagedBlob = blob;
    this.stagedPreviewUrl = URL.createObjectURL(blob);
    this.closeCropper();

    // Inline visual micro-feedback: highlight the frame & badge for 1.4s (no jarring global toast)
    this.justCropped = true;
    if (this.cropHighlightTimer) {
      clearTimeout(this.cropHighlightTimer);
    }
    this.cropHighlightTimer = setTimeout(() => {
      this.justCropped = false;
      this.cdr.detectChanges();
    }, 1400);

    this.blobChange.emit(this.stagedBlob);
    this.cdr.detectChanges();
  }

  removeImage(event?: Event): void {
    event?.stopPropagation();
    if (this.disabled) return;
    this.cleanupUrls();
    this.stagedBlob = null;
    this.value = '';
    this.blobChange.emit(null);
    this.valueChange.emit('');
    this.cdr.detectChanges();
  }

  openZoom(event?: Event): void {
    event?.stopPropagation();
    if (!this.displayUrl) return;
    this.lightboxOpen = true;
    this.cdr.detectChanges();
  }

  closeZoom(): void {
    this.lightboxOpen = false;
    this.cdr.detectChanges();
  }

  triggerSelect(): void {
    if (this.disabled) return;
    this.fileInputRef?.nativeElement.click();
  }

  private cleanupUrls(): void {
    if (this.stagedPreviewUrl) {
      URL.revokeObjectURL(this.stagedPreviewUrl);
      this.stagedPreviewUrl = null;
    }
    if (this.rawObjectUrl) {
      URL.revokeObjectURL(this.rawObjectUrl);
      this.rawObjectUrl = null;
    }
    if (this.tempCropperObjectUrl) {
      URL.revokeObjectURL(this.tempCropperObjectUrl);
      this.tempCropperObjectUrl = null;
    }
  }
}
