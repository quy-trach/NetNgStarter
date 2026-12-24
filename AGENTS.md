# AGENTS.md — NetNgStarter

Instructions for AI coding agents working in this repository.
Read [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) for the complete Clean Architecture, RBAC, and Angular 19 UI standards.

## Build & Verification Commands
- **Backend build**: `dotnet build NetNgStarter.slnx --configuration Release`
- **Backend security & unit tests (offline, SQLite in-memory)**: `dotnet test NetNgStarter.slnx --configuration Release`
- **EF Core pending model check**:
  ```bash
  dotnet tool restore
  dotnet tool run dotnet-ef migrations has-pending-model-changes \
    --project NetNgStarter.API/NetNgStarter.Infrastructure \
    --startup-project NetNgStarter.API/NetNgStarter.Api
  ```
- **Frontend type check & build**: `cd NetNgStarter.SPA && npx tsc --noEmit && npm run build`
- **Docker Compose config validation**: `docker compose --env-file .env.example config -q`

## Core Engineering Rules
- **Backend (.NET 10 / FastEndpoints / EF Core 10)**:
  - Keep `NetNgStarter.Domain` dependency-free; enforce RBAC via `mediator.HasPermissionAsync(...)` or `IsSystemAdministratorQuery`.
  - Wrap explicit database transactions (`BeginTransactionAsync`) in `dbContext.Database.CreateExecutionStrategy().ExecuteAsync(...)` to remain compatible with SQL `EnableRetryOnFailure`.
  - Preserve `SYSTEM_ADMIN` lockout safeguards (`SECURITY` module + `VIEW`/`CREATE`/`UPDATE`/`DELETE`) and `AuditSaveChangesInterceptor` redaction (`[REDACTED]`).
  - Store and compare timestamps in UTC (`DateTime.UtcNow`).
- **Frontend (Angular 19 / Bootstrap 5 / SCSS)**:
  - Reuse shared components in `src/app/shared/ui/` and patterns in `src/app/shared/styles/crud-patterns.scss` (keep component `.scss` under `10 kB`).
  - Keep `src/assets/i18n/vi.json` and `src/assets/i18n/en.json` at 100% key parity (enforced by CI).
  - Never hardcode `/api/` inside feature services—`apiBaseUrl` already resolves the API root.
- **Security & Git Hygiene**:
  - Never commit secrets or runtime files: `appsettings.json`, `.env`, `*.lic`, `*.sql`, `Logs/`, `wwwroot/uploads/*`.
  - Follow the branching, SemVer (`vMAJOR.MINOR.PATCH`), and `CHANGELOG.md` release checklist in `docs/ARCHITECTURE.md`; never create Git tags automatically without explicit release approval.
