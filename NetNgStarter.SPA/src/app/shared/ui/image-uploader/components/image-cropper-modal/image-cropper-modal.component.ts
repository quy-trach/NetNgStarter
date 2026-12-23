import {
  AfterViewInit,
  Component,
  ElementRef,
  EventEmitter,
  Input,
  NgZone,
  OnChanges,
  OnDestroy,
  Output,
  SimpleChanges,
  ViewChild,
  inject,
} from '@angular/core';

@Component({
  selector: 'app-image-cropper-modal',
  templateUrl: './image-cropper-modal.component.html',
  styleUrl: './image-cropper-modal.component.scss',
  standalone: false,
})
export class ImageCropperModalComponent implements OnChanges, AfterViewInit, OnDestroy {
  private readonly ngZone = inject(NgZone);

  @Input() isOpen = false;
  @Input() embedded = false;
  @Input() imageSource: string | null = null;
  @Input() titleKey = 'imageCropper.title';
  @Input() aspectRatio = 1.586; // Standard ID card aspect ratio (85.6mm / 53.98mm)
  @Input() processing = false;

  @Output() close = new EventEmitter<void>();
  @Output() apply = new EventEmitter<Blob>();
  @Output() loadError = new EventEmitter<void>();

  @ViewChild('canvasElement') canvasRef?: ElementRef<HTMLCanvasElement>;
  @ViewChild('viewportContainer') viewportRef?: ElementRef<HTMLDivElement>;
  @ViewChild('zoomInput') zoomInputRef?: ElementRef<HTMLInputElement>;
  @ViewChild('zoomDisplay') zoomDisplayRef?: ElementRef<HTMLSpanElement>;

  // Normalized transform states:
  // baseScale fits the image to the card frame (100%).
  // zoom is a relative user multiplier (1.0 = 100%, 0.5 = 50%, 3.0 = 300%).
  rotation = 0; // 0, 90, 180, 270
  baseScale = 1;
  zoom = 1;
  readonly minZoom = 0.5;
  readonly maxZoom = 3.0;
  offsetX = 0;
  offsetY = 0;

  // Logical crop viewport dimensions
  readonly cropWidth = 460;
  readonly cropHeight = 290; // 460 / 1.586 ≈ 290

  // Offscreen downscaled preview buffer for 120+ FPS interactive dragging
  private displayImage: HTMLCanvasElement | HTMLImageElement | null = null;
  private rawImage: HTMLImageElement | null = null;
  private ctx: CanvasRenderingContext2D | null = null;
  private animationFrameId: number | null = null;
  private settleTimerId: ReturnType<typeof setTimeout> | null = null;
  private pendingHighQuality = false;

  // Drag tracking (100% outside Angular zone)
  private isDragging = false;
  private startDragX = 0;
  private startDragY = 0;
  private startOffsetX = 0;
  private startOffsetY = 0;

  private viewInitialized = false;
  private cleanupListeners: (() => void)[] = [];

  ngOnChanges(changes: SimpleChanges): void {
    if (!this.viewInitialized) return;
    if ((changes['isOpen'] && this.isOpen) || (changes['imageSource'] && this.isOpen)) {
      this.resetTransforms();
      if (this.imageSource) {
        this.loadImage(this.imageSource);
      }
    }
  }

  ngAfterViewInit(): void {
    this.viewInitialized = true;
    this.setupEventsOutsideAngular();
    if (this.isOpen && this.imageSource) {
      this.resetTransforms();
      this.loadImage(this.imageSource);
    }
  }

  ngOnDestroy(): void {
    this.removeListeners();
    if (this.animationFrameId !== null) {
      cancelAnimationFrame(this.animationFrameId);
      this.animationFrameId = null;
    }
    if (this.settleTimerId !== null) {
      clearTimeout(this.settleTimerId);
      this.settleTimerId = null;
    }
    this.displayImage = null;
    this.rawImage = null;
    this.ctx = null;
  }

  private resetTransforms(): void {
    this.rotation = 0;
    this.baseScale = 1;
    this.zoom = 1;
    this.offsetX = 0;
    this.offsetY = 0;
    this.isDragging = false;
  }

  private loadImage(src: string): void {
    this.ngZone.runOutsideAngular(() => {
      const img = new Image();
      if (!src.startsWith('data:') && !src.startsWith('blob:')) {
        img.crossOrigin = 'anonymous';
      }
      img.onload = () => {
        this.rawImage = img;

        // Create lightweight 1080px preview buffer for zero-lag 120 FPS interactive canvas drawing.
        // Final export in onApply() still uses this.rawImage at full original resolution.
        const maxDim = Math.max(img.width, img.height);
        if (maxDim > 1080) {
          const ratio = 1080 / maxDim;
          const optCanvas = document.createElement('canvas');
          optCanvas.width = Math.round(img.width * ratio);
          optCanvas.height = Math.round(img.height * ratio);
          const optCtx = optCanvas.getContext('2d', { alpha: false });
          if (optCtx) {
            optCtx.imageSmoothingEnabled = true;
            optCtx.imageSmoothingQuality = 'high';
            optCtx.drawImage(img, 0, 0, optCanvas.width, optCanvas.height);
            this.displayImage = optCanvas;
          } else {
            this.displayImage = img;
          }
        } else {
          this.displayImage = img;
        }

        this.fitToFrame();
      };
      img.onerror = () => {
        this.ngZone.run(() => {
          this.loadError.emit();
        });
      };
      img.src = src;
    });
  }

  fitToFrame(): void {
    if (!this.displayImage) return;
    const isRotated90or270 = this.rotation % 180 !== 0;
    const imgW = isRotated90or270 ? this.displayImage.height : this.displayImage.width;
    const imgH = isRotated90or270 ? this.displayImage.width : this.displayImage.height;

    const scaleX = this.cropWidth / imgW;
    const scaleY = this.cropHeight / imgH;
    this.baseScale = Math.max(scaleX, scaleY);
    this.zoom = 1;
    this.offsetX = 0;
    this.offsetY = 0;

    this.updateZoomControls();
    this.requestRender(true);
  }

  rotateLeft(): void {
    this.rotation = (this.rotation - 90 + 360) % 360;
    this.fitToFrame();
  }

  rotateRight(): void {
    this.rotation = (this.rotation + 90) % 360;
    this.fitToFrame();
  }

  zoomIn(): void {
    this.setZoom(this.zoom + 0.15, true);
  }

  zoomOut(): void {
    this.setZoom(this.zoom - 0.15, true);
  }

  private setZoom(nextZoom: number, highQuality = false): void {
    const clamped = Math.max(this.minZoom, Math.min(this.maxZoom, +nextZoom.toFixed(2)));
    if (clamped === this.zoom) return;
    const ratio = clamped / this.zoom;
    this.zoom = clamped;
    this.offsetX *= ratio;
    this.offsetY *= ratio;
    this.clampOffsets();
    this.updateZoomControls();
    this.requestRender(highQuality);
    if (!highQuality) {
      this.scheduleHighQualitySettle();
    }
  }

  private clampOffsets(): void {
    if (!this.displayImage) return;
    const isRotated90or270 = this.rotation % 180 !== 0;
    const totalScale = this.baseScale * this.zoom;
    const renderedW = (isRotated90or270 ? this.displayImage.height : this.displayImage.width) * totalScale;
    const renderedH = (isRotated90or270 ? this.displayImage.width : this.displayImage.height) * totalScale;

    const maxOffsetX = Math.max((renderedW - this.cropWidth) / 2, this.cropWidth * 0.35);
    const maxOffsetY = Math.max((renderedH - this.cropHeight) / 2, this.cropHeight * 0.35);

    this.offsetX = Math.max(-maxOffsetX, Math.min(maxOffsetX, this.offsetX));
    this.offsetY = Math.max(-maxOffsetY, Math.min(maxOffsetY, this.offsetY));
  }

  private updateZoomControls(): void {
    if (this.zoomInputRef?.nativeElement) {
      this.zoomInputRef.nativeElement.value = this.zoom.toString();
    }
    if (this.zoomDisplayRef?.nativeElement) {
      this.zoomDisplayRef.nativeElement.textContent = `${Math.round(this.zoom * 100)}%`;
    }
  }

  private scheduleHighQualitySettle(): void {
    if (this.settleTimerId !== null) {
      clearTimeout(this.settleTimerId);
    }
    this.settleTimerId = setTimeout(() => {
      this.settleTimerId = null;
      this.requestRender(true);
    }, 100);
  }

  /**
   * Attaches all pointer, wheel, double-click, and range slider listeners
   * strictly outside Angular's zone so 0 Change Detection cycles run while dragging/zooming.
   */
  private setupEventsOutsideAngular(): void {
    const container = this.viewportRef?.nativeElement;
    if (!container) return;

    this.removeListeners();
    this.ctx = null;

    this.ngZone.runOutsideAngular(() => {
      const onPointerDown = (e: PointerEvent) => {
        if (e.button !== 0) return;
        this.isDragging = true;
        this.startDragX = e.clientX;
        this.startDragY = e.clientY;
        this.startOffsetX = this.offsetX;
        this.startOffsetY = this.offsetY;
        container.setPointerCapture?.(e.pointerId);
      };

      const onPointerMove = (e: PointerEvent) => {
        if (!this.isDragging) return;
        this.offsetX = this.startOffsetX + (e.clientX - this.startDragX);
        this.offsetY = this.startOffsetY + (e.clientY - this.startDragY);
        this.clampOffsets();
        this.requestRender(false);
      };

      const onPointerUp = (e: PointerEvent) => {
        if (!this.isDragging) return;
        this.isDragging = false;
        container.releasePointerCapture?.(e.pointerId);
        this.requestRender(true);
      };

      const onWheel = (e: WheelEvent) => {
        e.preventDefault();
        const delta = e.deltaY < 0 ? 0.08 : -0.08;
        this.setZoom(this.zoom + delta, false);
      };

      const onDblClick = () => {
        this.fitToFrame();
      };

      container.addEventListener('pointerdown', onPointerDown, { passive: true });
      container.addEventListener('pointermove', onPointerMove, { passive: true });
      container.addEventListener('pointerup', onPointerUp, { passive: true });
      container.addEventListener('pointercancel', onPointerUp, { passive: true });
      container.addEventListener('wheel', onWheel, { passive: false });
      container.addEventListener('dblclick', onDblClick, { passive: true });

      this.cleanupListeners.push(
        () => container.removeEventListener('pointerdown', onPointerDown),
        () => container.removeEventListener('pointermove', onPointerMove),
        () => container.removeEventListener('pointerup', onPointerUp),
        () => container.removeEventListener('pointercancel', onPointerUp),
        () => container.removeEventListener('wheel', onWheel),
        () => container.removeEventListener('dblclick', onDblClick),
      );

      const slider = this.zoomInputRef?.nativeElement;
      if (slider) {
        const onSliderInput = () => {
          const val = parseFloat(slider.value);
          if (!isNaN(val)) {
            this.setZoom(val, false);
          }
        };
        slider.addEventListener('input', onSliderInput, { passive: true });
        this.cleanupListeners.push(() => slider.removeEventListener('input', onSliderInput));
      }
    });
  }

  private removeListeners(): void {
    for (const cleanup of this.cleanupListeners) {
      cleanup();
    }
    this.cleanupListeners = [];
  }

  private requestRender(highQuality = false): void {
    if (highQuality) {
      this.pendingHighQuality = true;
    }
    if (this.animationFrameId !== null) return;
    this.animationFrameId = requestAnimationFrame(() => {
      this.animationFrameId = null;
      const useHigh = this.pendingHighQuality && !this.isDragging;
      this.pendingHighQuality = false;
      this.drawCanvas(useHigh);
    });
  }

  private drawCanvas(highQuality = false): void {
    const canvas = this.canvasRef?.nativeElement;
    if (!canvas || !this.displayImage) return;

    if (!this.ctx) {
      this.ctx = canvas.getContext('2d', { alpha: false });
    }
    const ctx = this.ctx;
    if (!ctx) return;

    ctx.imageSmoothingEnabled = true;
    ctx.imageSmoothingQuality = highQuality ? 'high' : 'low';

    ctx.fillStyle = '#0f172a';
    ctx.fillRect(0, 0, this.cropWidth, this.cropHeight);

    const totalScale = this.baseScale * this.zoom;

    ctx.save();
    ctx.translate(this.cropWidth / 2 + this.offsetX, this.cropHeight / 2 + this.offsetY);
    if (this.rotation !== 0) {
      ctx.rotate((this.rotation * Math.PI) / 180);
    }
    ctx.scale(totalScale, totalScale);
    ctx.drawImage(this.displayImage, -this.displayImage.width / 2, -this.displayImage.height / 2);
    ctx.restore();
  }

  onApply(): void {
    const source = this.rawImage || this.displayImage;
    if (!source) return;

    // Export high-definition 960 x 605 px card image from full-res rawImage
    const exportWidth = 960;
    const exportHeight = Math.round(exportWidth / this.aspectRatio);
    const exportCanvas = document.createElement('canvas');
    exportCanvas.width = exportWidth;
    exportCanvas.height = exportHeight;

    const ctx = exportCanvas.getContext('2d', { alpha: false });
    if (!ctx) return;

    ctx.imageSmoothingEnabled = true;
    ctx.imageSmoothingQuality = 'high';

    ctx.fillStyle = '#ffffff';
    ctx.fillRect(0, 0, exportWidth, exportHeight);

    const scaleFactor = exportWidth / this.cropWidth;
    const rawToDisplayRatio = this.displayImage ? source.width / this.displayImage.width : 1;
    const effectiveScale = (this.baseScale * this.zoom * scaleFactor) / rawToDisplayRatio;

    ctx.save();
    ctx.translate(exportWidth / 2 + this.offsetX * scaleFactor, exportHeight / 2 + this.offsetY * scaleFactor);
    if (this.rotation !== 0) {
      ctx.rotate((this.rotation * Math.PI) / 180);
    }
    ctx.scale(effectiveScale, effectiveScale);
    ctx.drawImage(source, -source.width / 2, -source.height / 2);
    ctx.restore();

    exportCanvas.toBlob(
      (blob) => {
        if (blob) {
          this.ngZone.run(() => {
            this.apply.emit(blob);
          });
        }
      },
      'image/jpeg',
      0.88,
    );
  }

  onCancel(): void {
    this.close.emit();
  }
}
