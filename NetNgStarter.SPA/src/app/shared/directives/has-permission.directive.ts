import {
  Directive,
  ElementRef,
  Input,
  OnChanges,
  Renderer2,
  SimpleChanges,
  TemplateRef,
  ViewContainerRef,
  effect,
} from '@angular/core';
import { PermissionService } from '../../core/services/2-security/permission.service';
import { PermissionActionType } from '../../core/models/2-security';

/**
 * Structural Directive: Conditionally includes an element if the current user
 * has the required function and action permission.
 *
 * Usage:
 *   *hasPermission="['TENANT_MANAGE', 'DELETE']"
 *   *hasPermission="['TENANT_MANAGE', 'EXPORT_EXCEL']"
 *   *hasPermission="['TENANT_MANAGE', 'EXPORT_PDF']"
 *   *hasPermission="'CREATE'"
 */
@Directive({
  selector: '[hasPermission]',
  standalone: false,
})
export class HasPermissionDirective implements OnChanges {
  @Input('hasPermission') permissionInput:
    | [string, PermissionActionType?]
    | string
    | null = null;

  @Input('hasPermissionElse') elseTemplateRef: TemplateRef<unknown> | null = null;

  private currentState: 'then' | 'else' | 'none' = 'none';

  constructor(
    private readonly templateRef: TemplateRef<unknown>,
    private readonly viewContainer: ViewContainerRef,
    private readonly permissionService: PermissionService,
  ) {
    effect(() => {
      this.permissionService.effectivePermissions();
      this.permissionService.effectiveActions();
      this.permissionService.isSystemAdmin();
      this.permissionService.permissionsLoaded();
      this.updateView();
    });
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['permissionInput'] || changes['elseTemplateRef']) {
      this.updateView();
    }
  }

  private updateView(): void {
    const hasAccess = this.checkAccess();

    if (hasAccess) {
      if (this.currentState !== 'then') {
        this.viewContainer.clear();
        this.viewContainer.createEmbeddedView(this.templateRef);
        this.currentState = 'then';
      }
    } else {
      if (this.elseTemplateRef) {
        if (this.currentState !== 'else') {
          this.viewContainer.clear();
          this.viewContainer.createEmbeddedView(this.elseTemplateRef);
          this.currentState = 'else';
        }
      } else if (this.currentState !== 'none') {
        this.viewContainer.clear();
        this.currentState = 'none';
      }
    }
  }

  private checkAccess(): boolean {
    if (!this.permissionInput) {
      return true;
    }

    if (Array.isArray(this.permissionInput)) {
      const functionCode = this.permissionInput[0] ?? '';
      const action = this.permissionInput[1] ?? 'VIEW';
      if (!functionCode) return true;
      return this.permissionService.checkFunctions(functionCode, action);
    }

    if (typeof this.permissionInput === 'string') {
      if (this.permissionInput.includes(':')) {
        const parts = this.permissionInput.split(':');
        const functionCode = parts[0];
        const action = (parts[1]?.toUpperCase() as PermissionActionType) || 'VIEW';
        return this.permissionService.checkFunctions(functionCode, action);
      }
      return this.permissionService.checkFunctions(this.permissionInput);
    }

    return true;
  }
}

/**
 * Attribute Directive: Disables a button/form control instead of hiding it
 * if the user lacks the required permission.
 */
@Directive({
  selector: '[disableIfNotPermitted]',
  standalone: false,
})
export class DisableIfNotPermittedDirective implements OnChanges {
  @Input('disableIfNotPermitted') permissionInput:
    | [string, PermissionActionType?]
    | string
    | null = null;

  constructor(
    private readonly el: ElementRef,
    private readonly renderer: Renderer2,
    private readonly permissionService: PermissionService,
  ) {
    effect(() => {
      this.permissionService.effectivePermissions();
      this.permissionService.effectiveActions();
      this.permissionService.isSystemAdmin();
      this.permissionService.permissionsLoaded();
      this.updateDisabledState();
    });
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['permissionInput']) {
      this.updateDisabledState();
    }
  }

  private updateDisabledState(): void {
    if (!this.permissionInput) {
      return;
    }

    let hasAccess = true;
    if (Array.isArray(this.permissionInput)) {
      const functionCode = this.permissionInput[0] ?? '';
      const action = this.permissionInput[1] ?? 'VIEW';
      hasAccess = this.permissionService.checkFunctions(functionCode, action);
    } else if (typeof this.permissionInput === 'string') {
      if (this.permissionInput.includes(':')) {
        const parts = this.permissionInput.split(':');
        hasAccess = this.permissionService.checkFunctions(
          parts[0],
          (parts[1]?.toUpperCase() as PermissionActionType) || 'VIEW',
        );
      } else {
        hasAccess = this.permissionService.checkFunctions(this.permissionInput);
      }
    }

    if (!hasAccess) {
      this.renderer.setAttribute(this.el.nativeElement, 'disabled', 'true');
      this.renderer.addClass(this.el.nativeElement, 'disabled');
    } else {
      this.renderer.removeAttribute(this.el.nativeElement, 'disabled');
      this.renderer.removeClass(this.el.nativeElement, 'disabled');
    }
  }
}
