# NetNgStarter — Architecture & Development Standards

Reference standards for building new business modules on top of **NetNgStarter (.NET 10 + Angular 19)**.

---

## 1. Backend Architecture (.NET 10)

### Clean Architecture Layering
- **Domain** (`NetNgStarter.Domain`): Pure business entities (`AppUser`, `Role`, `UserRole`, `Function`, `UserFunctionPermission`, `RefreshToken`, `AuditLog`) with zero framework or infrastructure dependencies.
- **Application** (`NetNgStarter.Application`): MediatR CQRS commands/queries, DTOs, service interfaces, Excel/PDF utilities, and permission checks (`2_CheckUserPermissionQuery`).
- **Infrastructure** (`NetNgStarter.Infrastructure`): `NetNgStarterDbContext`, EF Core Code-First migrations, `DatabaseSeeder`, `AuditSaveChangesInterceptor`, `SecurityCacheService`, `RefreshTokenStore`, and `LocalStorageService` (auto-WebP via SkiaSharp).
- **Api** (`NetNgStarter.Api`): FastEndpoints (REPR pattern), FluentValidation, JWT Bearer authentication, HTTP Security Headers middleware, `GlobalExceptionMiddleware`, Serilog request logging, `/health` database check, and Swagger/Scalar OpenAPI docs.
- **Tests** (`NetNgStarter.Tests`): Offline xUnit + in-memory SQLite relational test suite exercising real EF Core transactions, `ExecuteUpdateAsync`, and `SaveChangesInterceptor` across Refresh Token rotation/replay detection, password change, `SYSTEM_ADMIN` lockout & role demotion cleanup, and Audit Log redaction.

### Endpoint & Database Conventions
- Prefix all FastEndpoints groups with `api/` (e.g., `Configure("api/3.1/products", ...)`).
- Format Swagger tags consistently: `"0X. <Module> - X.Y <Feature>"` (e.g., `"02. Security - 2.3 Audit Logs"`).
- Protect business endpoints with `Policies("Authenticated")` and enforce granular permissions via:
  ```csharp
  mediator.HasPermissionAsync(actorUserId, "<FUNCTION_CODE>", PermissionAction.<Action>, ct)
  ```
- Use `.AsNoTracking()` for read-only queries and perform pagination in SQL (`CountAsync` + `Skip` / `Take`).
- Because SQL retry-on-failure (`EnableRetryOnFailure`) is enabled globally on `NetNgStarterDbContext`, any multi-step explicit transaction (`BeginTransactionAsync`) must execute inside `dbContext.Database.CreateExecutionStrategy().ExecuteAsync(...)`.
- Store and compare timestamps in **UTC** (`DateTime.UtcNow`) on the backend; convert to local timezone on the Angular client.

### Security, RBAC & Hardening Invariants
- **Refresh Tokens & Password Changes**: Raw tokens are 64-byte CSPRNG values hashed with SHA-256 before persistence (`RefreshTokens`). Rotation revokes the prior token; replay detection revokes the entire session `FamilyId`. Self-service `POST /api/auth/change-password` revokes all existing sessions (`PasswordChanged`) and issues a fresh token pair.
- **Unified `SYSTEM_ADMIN` Safeguards**: Every account holding the active `SYSTEM_ADMIN` role is locked from losing the `SECURITY` module or core CRUD actions (`VIEW`, `CREATE`, `UPDATE`, `DELETE`) on both API and UI. Demoting a `SYSTEM_ADMIN` to a non-admin role in `UpdateAccountAsync` automatically cleans up stale `SECURITY` rows from `UserFunctionPermissions` within the same transaction.
- **Audit Logging**: `AuditSaveChangesInterceptor` automatically tracks `CREATE`, `UPDATE`, and `DELETE` entity mutations (`AppUser`, `Role`, `Function`, etc.) along with `ActorUserId`, `ActorUsername`, `IpAddress`, `TraceId`, and changed JSON columns while redacting sensitive fields (`PasswordHash`, `Secret`, `TokenHash`).
- **Deployment Hardening**:
  - `Http:TrustAllProxies` defaults to `false` (loopback proxies only) so direct exposures cannot spoof `X-Forwarded-For` to bypass `Throttle` or forge Audit Log IPs; enable `true` only behind a trusted reverse proxy (as configured in `docker-compose.yml`).
  - Baseline security headers (`X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy`, `Permissions-Policy`) are emitted by both API middleware and Nginx; uploaded `.pdf` files under `/uploads/` include `Content-Disposition: attachment`.
  - `DatabaseSeeder` reads `Authentication:SeedAdminPassword` (`SEED_ADMIN_PASSWORD`); in non-Development environments, omitting it generates a one-time 20-character random password instead of falling back to `Admin@123`.

---

## 2. Frontend Standards (Angular 19)

### Shared UI Kit (`src/app/shared/ui/`)
Reuse shared UI primitives rather than duplicating markup or using unstyled native controls:
- `<app-page-header>` (topbar shows parent module; list pages use eyebrow-only mode while sub-forms render eyebrow + `<h1>`), `<app-modal>` (handles body scroll locking), `<app-change-password-modal>`, `<app-custom-select>`, `<app-date-picker>`, `<app-currency-input>`, `<app-image-uploader>` (cropper + lightbox), `<app-pagination>`, `<app-empty-state>`, `<app-loading-spinner>`, `ToastNotificationService`, and `ConfirmationDialogService`.

### Styling & Design Tokens
- Brand colors and semantic tokens (`--app-primary`, `--app-border`, `--app-status-*`) are centralized in `src/styles.scss`.
- Shared CRUD layout patterns (`.filter-card`, `.data-card`, `.crud-table`, `.status-badge`, `.btn-action-group`, `.audit-info-panel`) live in `src/app/shared/styles/crud-patterns.scss` (imported globally via `src/styles.scss`). Keep component `.scss` files lean and under the `10 kB` budget.
- Separate each component into `.ts`, `.html`, and `.scss` files (avoid inline styles).

### Bilingual i18n (`vi.json` / `en.json`) & API Calls
- Keep all UI copy in `src/assets/i18n/vi.json` and `en.json` with identical key parity (enforced by GitHub Actions CI).
- Preload translations before app initialization via `provideAppInitializer` in `app.module.ts` and switch languages through `CommonService`.
- `apiBaseUrl` in `src/app/core/api-config.ts` already resolves to `/api` (production Nginx proxy) or the local dev API base—feature services append only `/${modulePath}` without repeating `/api/`.

---

## 3. Document Export & Storage Conventions
- Store `.xlsx` report templates under `NetNgStarter.Api/Resources/Template/<Module>/<Feature>/` and resolve paths via `AppPath.Template(...)`.
- Generate Excel/PDF downloads through `ExcelUtility.DownloadExcel(...)` with `ConfigDownload` (backed by in-memory template caching and a `SemaphoreSlim` concurrency guard).
- Gate export endpoints and buttons using `EXPORT_EXCEL` / `EXPORT_PDF` permissions.
- Never commit commercial license files (`*.lic`), runtime logs (`Logs/`), uploaded media (`wwwroot/uploads/*`), or local secrets (`appsettings.json`, `.env`, `*.sql`).

---

## 4. Git Workflow, Versioning & Release Policy

### Branching
- Always branch feature/fix/perf/docs work from `develop` (`feat/*`, `fix/*`, `perf/*`, `chore/*`, `docs/*`) and merge back into `develop` via `--no-ff`.
- Keep `main` strictly for verified, user-approved releases. Do not merge every individual commit directly to `main`.

### Semantic Versioning (`vMAJOR.MINOR.PATCH`)
- **MAJOR (`vX.0.0`)**: Breaking architectural, API, or schema changes.
- **MINOR (`v1.X.0`)**: Release milestone aggregating one or more `feat:` additions from `develop`.
- **PATCH (`v1.X.Y`)**: Urgent hotfix, bug fix, security hardening, or performance release between minor milestones.
- **No Tag**: Pure documentation, formatting, or internal refactoring changes (`docs:`, `style:`, `refactor:`) remain on `develop` until the next scheduled release.

### Release Checklist
1. Update `CHANGELOG.md` (move items from `[Unreleased]` under the new version heading).
2. Merge `develop` into `main` (`--no-ff`) and create an annotated Git tag `vX.Y.Z` only upon explicit release approval.
3. Push `main --follow-tags` and publish the matching GitHub Release using the `CHANGELOG.md` notes.
