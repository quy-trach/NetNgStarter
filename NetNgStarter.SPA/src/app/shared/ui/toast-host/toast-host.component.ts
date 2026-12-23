import { Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ToastNotification, ToastNotificationService } from '../../../core/feedback/toast-notification.service';

interface ActiveToastTimer {
  timer: ReturnType<typeof setTimeout>;
  remainingTime: number;
  startTime: number;
}

@Component({
  selector: 'app-toast-host',
  templateUrl: './toast-host.component.html',
  styleUrl: './toast-host.component.scss',
  standalone: false,
})
export class ToastHostComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  notifications: ToastNotification[] = [];
  readonly exitingIds = new Set<number>();
  private readonly dismissTimers = new Map<number, ActiveToastTimer>();
  private readonly exitTimers = new Map<number, ReturnType<typeof setTimeout>>();

  constructor(private readonly toastService: ToastNotificationService) {}

  ngOnInit(): void {
    this.toastService.notifications$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((notification) => {
        this.notifications = [...this.notifications, notification];

        const duration = notification.type === 'warning'
          ? 7000
          : (notification.type === 'error' ? 5000 : 4500);

        this.startTimer(notification.id, duration);
      });

    this.toastService.clear$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.dismissTimers.forEach((active) => clearTimeout(active.timer));
        this.dismissTimers.clear();
        this.exitTimers.forEach((timer) => clearTimeout(timer));
        this.exitTimers.clear();
        this.exitingIds.clear();
        this.notifications = [];
      });

    this.destroyRef.onDestroy(() => {
      this.dismissTimers.forEach((active) => clearTimeout(active.timer));
      this.dismissTimers.clear();
      this.exitTimers.forEach((timer) => clearTimeout(timer));
      this.exitTimers.clear();
      this.exitingIds.clear();
    });
  }

  trackById(_index: number, item: ToastNotification): number {
    return item.id;
  }

  private startTimer(id: number, duration: number): void {
    const timer = setTimeout(() => this.dismiss(id), duration);
    this.dismissTimers.set(id, {
      timer,
      remainingTime: duration,
      startTime: Date.now(),
    });
  }

  pauseTimer(id: number): void {
    if (this.exitingIds.has(id)) {
      return;
    }
    const active = this.dismissTimers.get(id);
    if (active) {
      clearTimeout(active.timer);
      const elapsed = Date.now() - active.startTime;
      active.remainingTime = Math.max(0, active.remainingTime - elapsed);
    }
  }

  resumeTimer(id: number): void {
    if (this.exitingIds.has(id)) {
      return;
    }
    const active = this.dismissTimers.get(id);
    if (active && active.remainingTime > 0) {
      this.startTimer(id, active.remainingTime);
    }
  }

  dismiss(id: number): void {
    if (this.exitingIds.has(id)) {
      return;
    }

    const active = this.dismissTimers.get(id);
    if (active) {
      clearTimeout(active.timer);
      this.dismissTimers.delete(id);
    }

    this.exitingIds.add(id);

    const exitTimer = setTimeout(() => {
      this.notifications = this.notifications.filter((notification) => notification.id !== id);
      this.exitingIds.delete(id);
      this.exitTimers.delete(id);
    }, 300);

    this.exitTimers.set(id, exitTimer);
  }
}
