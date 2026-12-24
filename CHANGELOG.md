# Changelog

All notable changes to **NetNgStarter** are documented in this file.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

---

## [Unreleased]

### Added
- `CHANGELOG.md` and standardized Git Workflow, Semantic Versioning, and Release Policy in `docs/ARCHITECTURE.md`.

---

## [1.3.1] - 2026-12-24

### Performance
- Enabled `ChangeDetectionStrategy.OnPush` across `DatePicker`, `CustomSelect`, `Pagination`, and `Modal`.
- Eliminated duplicate `openPopup()` calendar builds in `DatePicker`, precomputed `minIso`/`maxIso` bounds, cached `yearRangeList` and `isTodayDisabled`, and added `trackBy` across calendar day/month/year grids.
- Replaced always-active `@HostListener('document:click' / 'document:keydown.escape')` listeners with lazy `Renderer2` listeners attached only while popups/modals are open.
- Removed heavy full-screen `backdrop-filter: blur(5px)` on `Modal` in favor of a lightweight translucent backdrop with `will-change: transform, opacity`.

---

## [1.3.0] - 2026-12-24

### Added
- Official `dotnet new` template (`.template.config/template.json`, short name `netng`) for one-command project scaffolding (`dotnet new netng -n MyProject`), automatically renaming PascalCase (`NetNgStarter`), kebab-case (`net-ng-starter`), lowercase (`netngstarter`), and generating a fresh `UserSecretsId` GUID.
- `AGENTS.md` engineering guide for AI coding agents.
- `2.3 Audit Logs` screenshot (`docs/screenshots/06-audit-logs.png`) and synchronized `README.md`, `docs/ARCHITECTURE.md`, and `appsettings.example.json`.

---

## [1.2.3] - 2026-12-24

### Security
- Restricted `ForwardedHeaders` (`Http:TrustAllProxies`, default `false`) so direct API exposures cannot spoof `X-Forwarded-For` headers to bypass `Throttle` or forge Audit Log IP addresses; enabled strictly behind Nginx in `docker-compose.yml`.
- Added HTTP Security Headers (`X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy`, `Permissions-Policy`) in both the .NET API middleware and Nginx (`server_tokens off`), and enforced `Content-Disposition: attachment` for uploaded `.pdf` files under `/uploads/`.
- Added `Authentication:SeedAdminPassword` (`SEED_ADMIN_PASSWORD`) support in `DatabaseSeeder`; in non-Development environments, omitting it now generates a one-time 20-character random password instead of falling back to `Admin@123`.
- Pinned patched NuGet versions (`Microsoft.Bcl.Cryptography 10.0.16`, `YamlDotNet 18.1.2`) to resolve `NU1903` high-severity transitive advisories (`0` warnings, `0` vulnerable packages).
- Bound Docker SQL Server port to `127.0.0.1:${SQL_PORT:-1433}:1433` to prevent unintended external network exposure.

---

## [1.2.2] - 2026-12-24

### Fixed
- Enforced consistent `SYSTEM_ADMIN` RBAC lockout safeguards on both API and UI: every account holding the active `SYSTEM_ADMIN` role is locked from losing the `SECURITY` module or core CRUD action permissions (`VIEW`, `CREATE`, `UPDATE`, `DELETE`).
- Automatically cleaned up stale `SECURITY` module rows in `UserFunctionPermissions` when demoting a `SYSTEM_ADMIN` account to non-admin roles in `UpdateAccountAsync`.
- Expanded `NetNgStarter.Tests` security suite from 12 to 17 xUnit tests.

---

## [1.2.1] - 2026-12-24

### Fixed
- Restored full-width form layout on wide desktop viewports by removing the left-aligned `max-width: 1160px` constraint on `.form-card` pages.

---

## [1.2.0] - 2026-12-24

### Added
- `NetNgStarter.Tests` offline xUnit + in-memory SQLite security test suite (Refresh Token rotation & replay detection, Change Password, Admin self-lockout, and Audit Log `[REDACTED]` verification) wired into GitHub Actions CI.
- Self-service Change Password modal (`POST /api/auth/change-password`) and Sign Out All Devices action in the topbar user menu.

### Changed
- Refined topbar & page header title hierarchy (topbar displays parent module; main list views use prominent eyebrow-only `<app-page-header>`).

### Fixed
- Resolved multi-viewport responsive layout issues across `1920px`, `1280px`, `768px`, and `390px`: prevented mobile topbar wrapping/overlap, fixed tablet/mobile sidebar drawer `z-index`, fixed mobile `.form-actions` button wrapping, balanced `2.2`/`2.3` laptop filter grids, stacked Home info cards on tablet, and expanded mobile modal width.

---

## [1.1.0] - 2026-12-23

### Added
- Rotating Refresh Tokens (`RefreshTokens` table, SHA-256 hash storage, `FamilyId` replay detection, `/auth/refresh`, `/auth/logout`, `/auth/revoke-all`, and Angular single-flight silent `401` refresh).
- Automatic EF Core `AuditSaveChangesInterceptor` (`AuditLogs` table, sensitive-field `[REDACTED]` masking) and `2.3 Audit Logs` screen with paginated diff viewer modal.
- GitHub Actions CI workflow (`.github/workflows/ci.yml`) and `MIT` license.
- Production Docker Compose stack (`docker-compose.yml`, `.env.example`, multi-stage API & Nginx SPA Dockerfiles).
- `docs/ARCHITECTURE.md` engineering standards.

---

## [1.0.0] - 2026-12-23

### Added
- Initial release of **NetNgStarter** (.NET 10 Clean Architecture + FastEndpoints + EF Core 10 + Angular 19 + Bootstrap 5).
- JWT Bearer authentication, dynamic database-driven 6-action RBAC (`2.1 Accounts`, `2.2 Function Catalog`), Auto-WebP media upload (`SkiaSharp`), Aspose Excel/PDF export engine, Shared Angular 19 UI Kit, and bilingual VI/EN i18n.
