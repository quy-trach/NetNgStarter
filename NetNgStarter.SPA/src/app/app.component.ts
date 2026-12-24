import { DOCUMENT } from '@angular/common';
import { Component, ElementRef, HostListener, Inject, ViewChild } from '@angular/core';
import { NavigationEnd, Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { filter, finalize } from 'rxjs';
import { AuthService } from './core/auth/auth.service';
import { ConfirmationDialogService } from './core/feedback/confirmation-dialog.service';
import { ToastNotificationService } from './core/feedback/toast-notification.service';
import { CommonService } from './core/services/common.service';
import { FunctionCatalogItem, SecurityApiService } from './features/2-security/2-security-api.service';
import { PermissionService } from './core/services/2-security/permission.service';

type Language = 'vi' | 'en';

type NavigationItem = {
  functionId: number;
  parentFunctionId: number | null;
  functionCode: string;
  nameVi: string;
  nameEn: string;
  functionType: string;
  route: string | null;
  icon: string | null;
  displayOrder: number;
  isSystemFunction: boolean;
  isActive: boolean;
  label: string;
  children: NavigationItem[];
  expanded: boolean;
};

@Component({
  selector: 'app-root',
  templateUrl: './app.component.html',
  standalone: false,
  styleUrl: './app.component.scss',
})
export class AppComponent {
  sidebarOpen = false;
  sidebarCollapsed = false;
  userMenuOpen = false;
  changePasswordOpen = false;
  revokingAllSessions = false;
  language: Language = 'vi';
  navigationGroups: NavigationItem[] = [];
  navigationLoading = false;
  navigationError = false;
  @ViewChild('userMenuRef') private readonly userMenuRef?: ElementRef<HTMLElement>;
  private functionRows: FunctionCatalogItem[] = [];

  constructor(
    @Inject(DOCUMENT) private readonly document: Document,
    private readonly translate: TranslateService,
    public readonly router: Router,
    public readonly authService: AuthService,
    private readonly securityApi: SecurityApiService,
    private readonly toast: ToastNotificationService,
    private readonly confirmation: ConfirmationDialogService,
    private readonly permissionService: PermissionService,
    private readonly commonService: CommonService,
  ) {
    this.language = this.commonService.currentLanguage;
    this.document.documentElement.lang = this.language;
    this.translate.onLangChange.subscribe((event) => {
      this.language = event.lang === 'en' ? 'en' : 'vi';
      this.document.documentElement.lang = this.language;
      if (this.functionRows.length > 0) {
        const expandedIds = new Set(
          this.navigationGroups.filter((g) => g.expanded).map((g) => g.functionId),
        );
        this.navigationGroups = this.buildNavigation(this.functionRows);
        if (expandedIds.size > 0) {
          for (const group of this.navigationGroups) {
            group.expanded = expandedIds.has(group.functionId);
          }
        } else {
          this.expandActiveParent(this.router.url);
        }
      }
    });
    this.authService.authenticationChanges.subscribe((isAuthenticated) => {
      if (isAuthenticated) {
        this.loadNavigation();
        this.permissionService.loadMyPermissions().subscribe();
      } else {
        this.navigationGroups = [];
        this.functionRows = [];
        this.permissionService.clearParams();
      }
    });
    this.securityApi.navigationRefresh$.subscribe(() => this.loadNavigation());
    this.router.events
      .pipe(filter((event): event is NavigationEnd => event instanceof NavigationEnd))
      .subscribe((event) => {
        this.userMenuOpen = false;
        this.expandActiveParent(event.urlAfterRedirects);
      });
  }

  get isSidebarExpanded(): boolean {
    return this.isMobileView() ? this.sidebarOpen : !this.sidebarCollapsed;
  }

  toggleSidebar(): void {
    this.userMenuOpen = false;
    if (this.isMobileView()) {
      this.sidebarOpen = !this.sidebarOpen;
      return;
    }

    this.sidebarCollapsed = !this.sidebarCollapsed;
  }

  toggleGroup(group: NavigationItem): void {
    this.userMenuOpen = false;
    if (group.children.length === 0) {
      if (group.route && this.isRouteAvailable(group.route)) {
        for (const item of this.navigationGroups) {
          item.expanded = false;
        }
        if (this.router.url !== group.route) {
          void this.router.navigateByUrl(group.route);
        }
        this.closeSidebar();
      }
      return;
    }

    const willExpand = !group.expanded;
    if (willExpand) {
      for (const item of this.navigationGroups) {
        item.expanded = false;
      }
    }
    group.expanded = willExpand;

    if (group.route && this.isRouteAvailable(group.route) && this.router.url !== group.route) {
      void this.router.navigateByUrl(group.route);
    }
  }

  isGroupActive(group: NavigationItem): boolean {
    const currentRoute = this.router.url.split('?')[0];
    if (group.children.length === 0 && group.route) {
      return currentRoute === group.route;
    }
    return group.children.some(
      (child) =>
        child.route === currentRoute ||
        (child.route !== null && child.route !== '/' && currentRoute.startsWith(`${child.route}/`)),
    );
  }

  get currentPageTitle(): string {
    const currentRoute = this.router.url.split('?')[0];
    const currentFunction = this.functionRows.find(
      (item) =>
        item.route === currentRoute ||
        (item.route !== null && item.route !== '/' && currentRoute.startsWith(`${item.route}/`)),
    );

    if (currentFunction) {
      if (currentFunction.parentFunctionId !== null) {
        const parent = this.functionRows.find(
          (item) => item.functionId === currentFunction.parentFunctionId,
        );
        if (parent) {
          return this.localizedName(parent);
        }
      }
      return this.localizedName(currentFunction);
    }

    if (currentRoute.startsWith('/security')) {
      return this.translate.instant('security.title');
    }

    return this.translate.instant('home.title');
  }

  isRouteAvailable(route: string | null): route is string {
    if (!route) {
      return false;
    }
    if (route === '/') {
      return this.router.config.some((configuredRoute) => configuredRoute.path === '');
    }

    const path = route.replace(/^\/+/, '').replace(/\/+$/, '');
    return this.router.config.some((configuredRoute) => {
      if (!configuredRoute.path || configuredRoute.path === '**') {
        return false;
      }
      return configuredRoute.path === path || path.startsWith(`${configuredRoute.path}/`);
    });
  }

  retryNavigation(): void {
    this.loadNavigation();
  }

  private loadNavigation(): void {
    this.navigationLoading = true;
    this.navigationError = false;
    this.securityApi.getNavigation().subscribe({
      next: (functions) => {
        this.functionRows = functions;
        this.navigationGroups = this.buildNavigation(functions);
        this.expandActiveParent(this.router.url);
        this.navigationLoading = false;
      },
      error: () => {
        this.navigationError = true;
        this.navigationLoading = false;
      },
    });
  }

  private buildNavigation(functions: FunctionCatalogItem[]): NavigationItem[] {
    const items = new Map<number, NavigationItem>();
    for (const functionRow of functions) {
      items.set(functionRow.functionId, {
        ...functionRow,
        label: this.localizedName(functionRow),
        children: [],
        expanded: false,
      });
    }

    const roots: NavigationItem[] = [];
    for (const item of items.values()) {
      const parent = item.parentFunctionId === null ? undefined : items.get(item.parentFunctionId);
      if (parent) {
        parent.children.push(item);
      } else if (item.parentFunctionId === null) {
        roots.push(item);
      }
    }

    const sortItems = (itemsToSort: NavigationItem[]): void => {
      itemsToSort.sort((left, right) =>
        left.displayOrder - right.displayOrder || left.functionId - right.functionId);
      for (const item of itemsToSort) {
        sortItems(item.children);
      }
    };
    sortItems(roots);
    return roots;
  }

  private localizedName(item: Pick<FunctionCatalogItem, 'nameVi' | 'nameEn'>): string {
    return this.language === 'vi' ? item.nameVi : item.nameEn;
  }

  private expandActiveParent(url: string): void {
    const route = url.split('?')[0];
    const activeFunction = this.functionRows.find((item) =>
      item.route === route || (item.route !== null && item.route !== '/' && route.startsWith(`${item.route}/`)));
    const activeGroup = this.navigationGroups.find((group) =>
      group.functionId === activeFunction?.functionId ||
      group.functionId === activeFunction?.parentFunctionId ||
      group.children.some((child) => child.functionId === activeFunction?.functionId));
    if (activeGroup) {
      for (const group of this.navigationGroups) {
        group.expanded = (group === activeGroup && group.children.length > 0);
      }
    }
  }

  closeSidebar(): void {
    this.sidebarOpen = false;
    this.userMenuOpen = false;
  }

  setLanguage(language: Language): void {
    this.userMenuOpen = false;
    this.language = language;
    void this.commonService.setLanguage(language);
  }

  toggleUserMenu(event?: Event): void {
    event?.stopPropagation();
    this.userMenuOpen = !this.userMenuOpen;
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    if (!this.userMenuOpen) {
      return;
    }
    const target = event.target as Node | null;
    if (target && this.userMenuRef?.nativeElement.contains(target)) {
      return;
    }
    this.userMenuOpen = false;
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    if (this.userMenuOpen) {
      this.userMenuOpen = false;
    }
    if (this.sidebarOpen) {
      this.sidebarOpen = false;
    }
  }

  @HostListener('window:resize')
  onWindowResize(): void {
    if (!this.isMobileView() && this.sidebarOpen) {
      this.sidebarOpen = false;
    }
  }

  openChangePassword(): void {
    this.userMenuOpen = false;
    this.changePasswordOpen = true;
  }

  closeChangePassword(): void {
    this.changePasswordOpen = false;
  }

  revokeAllSessions(): void {
    this.userMenuOpen = false;
    if (this.revokingAllSessions) {
      return;
    }

    this.confirmation
      .confirmWarning('auth.revokeAllConfirm', undefined, {
        confirmLabelKey: 'auth.revokeAllSessions',
      })
      .subscribe((confirmed) => {
        if (!confirmed) {
          return;
        }

        this.revokingAllSessions = true;
        this.authService
          .revokeAllSessions()
          .pipe(finalize(() => (this.revokingAllSessions = false)))
          .subscribe({
            next: () => this.toast.info('auth.revokeAllSuccess'),
            error: (error) => this.toast.handleHttpError(error, {}, 'auth.requestFailed'),
          });
      });
  }

  logout(): void {
    this.userMenuOpen = false;
    this.toast.info('auth.signedOut');
    this.authService.logout();
  }

  private isMobileView(): boolean {
    return this.document.defaultView?.matchMedia('(max-width: 900px)').matches ?? false;
  }
}
