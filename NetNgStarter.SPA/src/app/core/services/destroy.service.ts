import { Injectable, OnDestroy } from '@angular/core';
import { Subject } from 'rxjs';

@Injectable()
export class DestroyService implements OnDestroy {
  readonly destroys$ = new Subject<void>();

  ngOnDestroy(): void {
    this.destroys$.next();
    this.destroys$.complete();
  }
}
