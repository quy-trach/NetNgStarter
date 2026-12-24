# 🚀 NetNgStarter

<p align="center">
  <strong>Production-Ready .NET 10 + Angular 19 Enterprise Starter Kit (Clean Architecture, JWT Auth, Dynamic 6-Action RBAC & Shared UI Kit)</strong>
</p>

<p align="center">
  <a href="https://github.com/quy-trach/NetNgStarter/actions/workflows/ci.yml"><img src="https://img.shields.io/github/actions/workflow/status/quy-trach/NetNgStarter/ci.yml?branch=main&style=for-the-badge&logo=githubactions&logoColor=white&label=CI%20Build" alt="CI Build" /></a>
  <a href="https://dotnet.microsoft.com/"><img src="https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 10" /></a>
  <a href="https://fast-endpoints.com/"><img src="https://img.shields.io/badge/FastEndpoints-REPR%20Pattern-00A98F?style=for-the-badge&logo=fastapi&logoColor=white" alt="FastEndpoints" /></a>
  <a href="https://angular.dev/"><img src="https://img.shields.io/badge/Angular-19.0-DD0031?style=for-the-badge&logo=angular&logoColor=white" alt="Angular 19" /></a>
  <a href="https://www.typescriptlang.org/"><img src="https://img.shields.io/badge/TypeScript-5.x-3178C6?style=for-the-badge&logo=typescript&logoColor=white" alt="TypeScript" /></a>
  <a href="https://getbootstrap.com/"><img src="https://img.shields.io/badge/Bootstrap-5.3-7952B3?style=for-the-badge&logo=bootstrap&logoColor=white" alt="Bootstrap 5" /></a>
  <a href="https://www.microsoft.com/sql-server"><img src="https://img.shields.io/badge/SQL%20Server-EF%20Core%2010-CC292B?style=for-the-badge&logo=microsoftsqlserver&logoColor=white" alt="SQL Server" /></a>
  <a href="docker-compose.yml"><img src="https://img.shields.io/badge/Docker-Compose-2496ED?style=for-the-badge&logo=docker&logoColor=white" alt="Docker Compose" /></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-0EA5E9?style=for-the-badge" alt="MIT License" /></a>
</p>

---

## 📖 Overview

**NetNgStarter** is a clean, reusable full-stack starter template extracted for launching new enterprise web applications in minutes instead of weeks. It ships with the complete core foundation every business application requires—without any domain-specific bloat:

- **JWT Bearer + Rotating Refresh Tokens & Self-Service Auth**: PBKDF2-SHA256 (`310,000` iterations) password hashing, FastEndpoints rate limiting (`Throttle`), SHA-256 hashed refresh tokens with family-based replay/reuse detection (`/auth/refresh`, `/auth/logout`, `/auth/revoke-all`), self-service password change (`/auth/change-password` with automatic revocation of other sessions), active-user checks, and single-flight Angular silent auto-refresh on `401`.
- **Dynamic Database-Driven RBAC (`2-Security`)**:
  - **2.1 Account Management**: User CRUD, password reset, multi-role assignment, granular **6-action permission matrix** (`VIEW`, `CREATE`, `UPDATE`, `DELETE`, `EXPORT_EXCEL`, `EXPORT_PDF`), consistent `SYSTEM_ADMIN` locks (protecting the Security module and core CRUD actions for all administrators), last-admin protection, and automatic stale-permission cleanup on role demotion.
  - **2.2 Function Catalog**: Hierarchical bilingual (`NameVi` / `NameEn`) module & feature catalog that dynamically renders the Angular sidebar navigation.
  - **2.3 Audit Logs**: Automatic EF Core `SaveChangesInterceptor` tracking `CREATE` / `UPDATE` / `DELETE` changes, actor, IP, `TraceId`, and sensitive-field redaction, paired with a paginated diff viewer UI.
- **EF Core Code-First Migration & Auto-Seeder**: Point to any empty SQL Server database and run the API—it automatically migrates the **7 core tables** (`AppUsers`, `Roles`, `UserRoles`, `Functions`, `UserFunctionPermissions`, `RefreshTokens`, `AuditLogs`) and seeds default roles, navigation items, and the initial `admin` account (supports `SEED_ADMIN_PASSWORD` or auto-generates a one-time strong password in Production).
- **Automated Security Tests, CI & One-Command Docker Stack**:
  - **17 offline xUnit security tests** (`NetNgStarter.Tests` using in-memory SQLite relational transactions) verifying Refresh Token rotation & replay detection, password changes, `SYSTEM_ADMIN` lockout & demotion safeguards, and Audit Log redaction.
  - GitHub Actions CI verifying .NET 10 Release build, `dotnet test`, EF Core migration consistency, Angular 19 build, VI/EN i18n parity, and `docker-compose.yml` validity.
  - Multi-stage Dockerfiles + `docker-compose.yml` (SQL Server 2022 bound to `127.0.0.1` + .NET 10 API + hardened Nginx Angular SPA).
- **Shared Platform Utilities**:
  - **Excel & PDF Export Engine** (`Aspose.Cells` Smart Markers + Background Warm-up + RAM Template Cache + `SemaphoreSlim` concurrency guard).
  - **Auto-WebP Media Upload** (`IStorageService` / `LocalStorageService` with file-signature validation, EXIF rotation, resize `≤ 1600px`, WebP compression via `SkiaSharp`, and `Content-Disposition: attachment` for uploaded PDFs).
  - **Hardened Infrastructure**: HTTP Security Headers (`nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy`, `Permissions-Policy`), configurable `Http:TrustAllProxies`, Serilog daily rolling logs (`Logs/`), `GlobalExceptionMiddleware`, live SQL `GET /health`, SQL `EnableRetryOnFailure`, `IMemoryCache` security caching with instant invalidation, Brotli/Gzip response compression, configurable CORS, and Swagger/Scalar docs.
- **Shared Angular 19 UI Kit, Responsive Layout & Bilingual i18n**:
  - Verified responsive across large desktop (`1920px`), laptop (`1280px`), tablet (`768px`), and mobile (`390px`) with slide-over drawer navigation.
  - Preloaded VI/EN `@ngx-translate` via `provideAppInitializer` (zero raw-key flicker).
  - Reusable UI components: `<app-modal>`, `<app-change-password-modal>`, `<app-custom-select>`, `<app-date-picker>`, `<app-currency-input>`, `<app-image-uploader>` (with Canvas Cropper & Lightbox), `<app-pagination>`, `<app-empty-state>`, `<app-loading-spinner>`, `<app-page-header>`, `ToastNotificationService`, `ConfirmationService`, `crud-patterns.scss`, and `_template_crud/`.
  - Neutral `--app-*` CSS design tokens in `src/styles.scss` so rebranding a new project takes seconds.

---

## 📸 Screenshots

<table>
  <tr>
    <td width="50%" align="center">
      <strong>Sign In (Bilingual VI / EN)</strong><br />
      <img src="docs/screenshots/01-login.png" alt="NetNgStarter Login Screen" width="100%" />
    </td>
    <td width="50%" align="center">
      <strong>Starter Home Workspace</strong><br />
      <img src="docs/screenshots/02-home.png" alt="NetNgStarter Home Workspace" width="100%" />
    </td>
  </tr>
  <tr>
    <td width="50%" align="center">
      <strong>2.1 Account Management</strong><br />
      <img src="docs/screenshots/03-accounts.png" alt="2.1 Account Management" width="100%" />
    </td>
    <td width="50%" align="center">
      <strong>2.2 Function Catalog (Dynamic Navigation)</strong><br />
      <img src="docs/screenshots/05-functions.png" alt="2.2 Function Catalog" width="100%" />
    </td>
  </tr>
  <tr>
    <td width="50%" align="center">
      <strong>2.1 Account Authorizations (6-Action RBAC Matrix)</strong><br />
      <img src="docs/screenshots/04-authorizations.png" alt="Account Authorizations - 6-Action RBAC Matrix" width="100%" />
    </td>
    <td width="50%" align="center">
      <strong>2.3 Audit Logs (Automatic Change Tracking)</strong><br />
      <img src="docs/screenshots/06-audit-logs.png" alt="2.3 Audit Logs - Automatic Change Tracking" width="100%" />
    </td>
  </tr>
</table>

---

## 📁 Solution Structure

```text
NetNgStarter/
├── .template.config/template.json         # `dotnet new netng` template definition (auto-renames everything)
├── .github/workflows/ci.yml               # GitHub Actions CI (.NET 10 + xUnit + Angular 19 + Compose check)
├── .config/dotnet-tools.json              # Local dotnet-ef CLI manifest
├── docker-compose.yml                     # Full-stack containers (SQL Server + API + Nginx Web)
├── .env.example                           # Environment template for Docker deployment
├── NetNgStarter.slnx
├── LICENSE
├── NetNgStarter.API/
│   ├── Dockerfile                         # Multi-stage .NET 10 API image
│   ├── NetNgStarter.Domain/               # Core Entities (AppUser, Role, UserRole, Function, RefreshToken, AuditLog)
│   ├── NetNgStarter.Application/          # CQRS Commands/Queries, Auth, 2-Security, ExcelUtility, AsposeUtility
│   ├── NetNgStarter.Infrastructure/       # NetNgStarterDbContext, EF Migrations, AuditInterceptor, Seeder, Cache, Storage
│   ├── NetNgStarter.Api/                  # FastEndpoints, Serilog, HealthCheck, Security Headers, JWT, Swagger
│   └── NetNgStarter.Tests/                # xUnit + SQLite In-Memory Security Test Suite (Auth, RBAC, Audit)
│
├── NetNgStarter.SPA/
│   ├── Dockerfile                         # Multi-stage Angular 19 + Nginx reverse-proxy image
│   ├── nginx.conf                         # SPA routing, security headers, gzip, cache & /api + /uploads proxy
│   ├── src/environments/                  # environment.ts (dev) & environment.prod.ts (prod fileReplacements)
│   ├── src/app/core/                      # Auth + Silent Refresh, Guards, Interceptors, CacheService, 2-Security
│   ├── src/app/features/
│   │   ├── auth/                          # Login page with bilingual toggle
│   │   ├── 1-home/                        # Minimalist starter Home workspace
│   │   ├── 2-security/                    # 2.1 Accounts, 2.2 Functions, 2.3 Audit Logs
│   │   └── _template_crud/                # Reference CRUD module template
│   ├── src/app/shared/                    # 12 Reusable UI Components, *hasPermission, crud-patterns.scss
│   └── src/assets/i18n/                   # Synchronized VI/EN dictionaries (vi.json, en.json)
│
├── docs/
│   ├── ARCHITECTURE.md                    # Engineering, Security & UI Development Standards
│   └── screenshots/                       # UI Showcase Gallery
└── README.md
```

---

## 🚀 Quick Start

### Option A — Scaffold a New Project with `dotnet new` (Recommended)
Install this repository once as a local .NET template, then generate new projects with every namespace, solution, project, Docker service, Angular workspace, and `UserSecretsId` renamed automatically:

```bash
git clone https://github.com/quy-trach/NetNgStarter.git
dotnet new install ./NetNgStarter

# Generate your new project anywhere (automatically renames NetNgStarter -> MyCompanyApp)
dotnet new netng -n MyCompanyApp
cd MyCompanyApp
```

---

### Option B — Run Full Stack with Docker (1 Command)
Prerequisites: [Docker Desktop](https://www.docker.com/products/docker-desktop/) or Docker Engine + Compose v2 (`>= 2 GB RAM` recommended for SQL Server 2022).

```bash
cp .env.example .env
# Edit .env to set strong MSSQL_SA_PASSWORD, JWT_SIGNING_KEY (>= 32 chars), and SEED_ADMIN_PASSWORD
docker compose up -d --build
```

Open `http://localhost:8080/` and sign in as `admin` using the `SEED_ADMIN_PASSWORD` configured in `.env` *(if left blank in `Production`, a one-time 20-character password is automatically generated and printed once in `docker compose logs api`)*. SQL Server is bound to `127.0.0.1:1433` only, while Nginx serves the Angular SPA with security headers and reverse-proxies `/api` and `/uploads` to the .NET API container.

---

### Option C — Local Development

#### Prerequisites
- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Node.js](https://nodejs.org/) (v20.x or v22.x LTS)
- [Microsoft SQL Server](https://www.microsoft.com/sql-server)

#### 1. Run Backend (`NetNgStarter.API`)
1. Copy `NetNgStarter.API/NetNgStarter.Api/appsettings.example.json` to `appsettings.json` (gitignored) and update your SQL Server connection string (`Database=NetNgStarterDb`).
2. Start the API (automatically creates & migrates `NetNgStarterDb` and seeds the default admin on first run):
   ```powershell
   dotnet run --project .\NetNgStarter.API\NetNgStarter.Api --launch-profile http
   ```
   - **Swagger UI**: `http://localhost:5161/swagger`
   - **Scalar Docs**: `http://localhost:5161/scalar`
   - **Health Check**: `http://localhost:5161/health`

#### 2. Run Frontend (`NetNgStarter.SPA`)
```powershell
cd NetNgStarter.SPA
npm install
npm start
```
Open `http://localhost:4200/` and sign in with the seeded development administrator account:
- **Username**: `admin`
- **Password**: `Admin@123` *(Development fallback only; configure `Authentication:SeedAdminPassword` in production)*

#### 3. Run Automated Security Tests (Offline — No SQL Server Required)
```powershell
dotnet test NetNgStarter.slnx
```

---

## 🧩 Adding Your First Business Module

1. **Add Entities & DbSet**: Add your domain entities in `NetNgStarter.Domain/<Module>/` and register `DbSet<T>` in `NetNgStarterDbContext.cs`.
2. **Generate EF Core Migration**:
   ```powershell
   dotnet tool restore
   cd NetNgStarter.API
   dotnet tool run dotnet-ef migrations add AddYourModule --project NetNgStarter.Infrastructure --startup-project NetNgStarter.Api --output-dir Data\Migrations
   ```
3. **Add CQRS + FastEndpoints**: Follow the `2-Security` pattern using `mediator.HasPermissionAsync(actorUserId, "YOUR_FUNCTION_CODE", PermissionAction.View, ct)`.
4. **Register Menu & Permissions**: Add your new module/feature in **2.2 Function Catalog** (`/security/functions`) and grant permissions in **2.1 Account Management** (`/security/accounts`).
5. **Scaffold Angular Module**: Copy `src/app/features/_template_crud/` and reuse components from `src/app/shared/ui/`.
6. **Rebrand Theme**: Edit `--app-primary` and brand tokens at the top of `NetNgStarter.SPA/src/styles.scss`.
