import { DOCUMENT } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, Inject, OnInit, inject } from '@angular/core';
import { finalize } from 'rxjs';
import { InjectBase } from '../../core/utilities/inject-base';
import { AuthService } from '../../core/auth/auth.service';
import { LANGUAGE_KEY } from '../../core/services/common.service';

const REMEMBER_USERNAME_KEY = 'app.remember_username';

@Component({
  selector: 'app-login',
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
  standalone: false,
})
export class LoginComponent extends InjectBase implements OnInit {
  private readonly authService = inject(AuthService);

  submitting = false;
  showPassword = false;
  rememberMe = false;
  currentLang: 'vi' | 'en' = 'vi';

  form = {
    username: '',
    password: '',
  };

  constructor(@Inject(DOCUMENT) private readonly document: Document) {
    super();
  }

  ngOnInit(): void {
    const savedLang = this.document.defaultView?.localStorage.getItem(LANGUAGE_KEY);
    this.currentLang = savedLang === 'en' ? 'en' : 'vi';

    const savedUsername = this.document.defaultView?.localStorage.getItem(REMEMBER_USERNAME_KEY);
    if (savedUsername) {
      this.form.username = savedUsername;
      this.rememberMe = true;
    }
  }

  togglePasswordVisibility(): void {
    this.showPassword = !this.showPassword;
  }

  changeLang(lang: 'vi' | 'en'): void {
    if (this.currentLang === lang) {
      return;
    }
    this.currentLang = lang;
    this.commonService.setLanguage(lang);
  }

  submit(): void {
    this.submitting = true;
    const trimmedUsername = this.form.username.trim();

    if (this.rememberMe && trimmedUsername) {
      this.document.defaultView?.localStorage.setItem(REMEMBER_USERNAME_KEY, trimmedUsername);
    } else {
      this.document.defaultView?.localStorage.removeItem(REMEMBER_USERNAME_KEY);
    }

    const credentials = {
      username: trimmedUsername,
      password: this.form.password,
    };

    this.authService
      .login(credentials)
      .pipe(finalize(() => (this.submitting = false)))
      .subscribe({
        next: () => this.toast.success('auth.signedIn'),
        error: (error: HttpErrorResponse) => {
          const message =
            error.status === 401
              ? 'auth.invalidCredentials'
              : error.status === 429
                ? 'auth.tooManyRequests'
                : error.status === 0
                  ? 'auth.connectionError'
                  : 'auth.requestFailed';
          this.toast.error(message);
        },
      });
  }
}
