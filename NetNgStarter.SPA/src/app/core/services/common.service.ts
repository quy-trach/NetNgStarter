import { DOCUMENT } from '@angular/common';
import { Inject, Injectable } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';

export const LANGUAGE_KEY = 'app.language';
export type AppLanguage = 'vi' | 'en';

@Injectable({ providedIn: 'root' })
export class CommonService {
  private readonly loadedLangs = new Set<AppLanguage>();

  constructor(
    @Inject(DOCUMENT) private readonly document: Document,
    private readonly translate: TranslateService,
  ) {}

  get currentLanguage(): AppLanguage {
    const saved = this.document.defaultView?.localStorage.getItem(LANGUAGE_KEY);
    return saved === 'en' ? 'en' : 'vi';
  }

  async initLanguage(): Promise<void> {
    const lang = this.currentLanguage;
    this.document.documentElement.lang = lang;
    await this.ensureLanguageLoaded(lang);
    this.translate.setFallbackLang(lang);
    await firstValueFrom(this.translate.use(lang));
  }

  async setLanguage(lang: AppLanguage): Promise<void> {
    this.document.documentElement.lang = lang;
    this.document.defaultView?.localStorage.setItem(LANGUAGE_KEY, lang);
    await this.ensureLanguageLoaded(lang);
    await firstValueFrom(this.translate.use(lang));
  }

  private async ensureLanguageLoaded(lang: AppLanguage): Promise<void> {
    if (this.loadedLangs.has(lang)) {
      return;
    }

    const mod =
      lang === 'en'
        ? await import('../../../assets/i18n/en.json')
        : await import('../../../assets/i18n/vi.json');

    this.translate.setTranslation(lang, mod.default, true);
    this.loadedLangs.add(lang);
  }
}
