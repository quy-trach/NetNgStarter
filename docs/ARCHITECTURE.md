# NetNgStarter — Architecture & Development Standards

Reference standards for building new business modules on top of **NetNgStarter (.NET 10 + Angular 19)**.

---

## 1. Backend Architecture (.NET 10)

### Clean Architecture Layering
- **Domain** (`NetNgStarter.Domain`): Pure business entities (`AppUser`, `Role`, `UserRole`, `Function`, `UserFunctionPermission`, `RefreshToken`, `AuditLog`) with zero framework or infrastructure dependencies.
- **Application** (`NetNgStarter.Application`): MediatR CQRS commands/queries, DTOs, service interfaces, Excel/PDF utilities, and permission checks (`2_CheckUserPermissionQuery`).
- **Infrastructure** (`NetNgStarter.Infrastructure`): `NetNgStarterDbContext`, EF Core Code-First migrations, `DatabaseSeeder`, `AuditSaveChangesInterceptor`, `SecurityCacheService`, `RefreshTokenStore`, and `LocalStorageService` (auto-WebP via SkiaSharp).
- **Api** (`NetNgStarter.Api`): FastEndpoints (REPR pattern), FluentValidation, JWT Bearer authentication, `GlobalExceptionMiddleware`, Serilog request logging, `/health` database check, and Swagger/Scalar OpenAPI docs.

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

### Audit Trail & Refresh Token Security
- **Refresh Tokens**: Raw tokens are 64-byte CSPRNG values hashed with SHA-256 before persistence (`RefreshTokens`). Rotation revokes the prior token; replay detection revokes the entire session `FamilyId`.
- **Audit Logging**: `AuditSaveChangesInterceptor` automatically tracks `CREATE`, `UPDATE`, and `DELETE` entity mutations (`AppUser`, `Role`, `Function`, etc.) along with `ActorUserId`, `ActorUsername`, `IpAddress`, `TraceId`, and changed JSON columns while redacting sensitive fields (`PasswordHash`, `Secret`, `TokenHash`).

---

## 2. Frontend Standards (Angular 19)

### Shared UI Kit (`src/app/shared/ui/`)
Reuse shared UI primitives rather than duplicating markup or using unstyled native controls:
- `<app-page-header>`, `<app-modal>` (handles body scroll locking), `<app-custom-select>`, `<app-date-picker>`, `<app-currency-input>`, `<app-image-uploader>` (cropper + lightbox), `<app-pagination>`, `<app-empty-state>`, `<app-loading-spinner>`, `ToastNotificationService`, and `ConfirmationDialogService`.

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
