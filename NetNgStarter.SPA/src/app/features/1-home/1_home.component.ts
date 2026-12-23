import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-home',
  templateUrl: './1_home.component.html',
  styleUrl: './1_home.component.scss',
  standalone: false,
})
export class HomeComponent {
  readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  goTo(route: string): void {
    void this.router.navigateByUrl(route);
  }
}
