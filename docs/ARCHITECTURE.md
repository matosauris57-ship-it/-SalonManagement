# SalonManagement — architecture notes (post-hardening)

## Runtime

- Target framework: **.NET 11 (`net11.0`)**
- SDK pinned in `global.json` to `11.0.100` (rollForward: latestFeature)
- Microsoft.* packages aligned to **11.0.0** (EF Core, Identity, JwtBearer, Mvc.Testing)

## Layers

- **Salon.Domain** — entities, enums, repository ports. No NuGet infra packages.
- **Salon.Application** — use-case handlers, DTOs, FluentValidation, MediatR pipeline, DI `AddApplication()`.
- **Salon.Infrastructure** — EF Core, Identity, JWT/refresh tokens, BCrypt, repositories, `AddInfrastructure()`.
- **Salon.API** — HTTP, Serilog, rate limiting, Swagger, exception middleware.
- **docs/ui-reference/glowbook/** — UI reference only (see `GLOWBOOK_UI_MAP.md`, `FRONTEND_SECURITY.md`). Production UI is `salon-frontend`.

## Security

- Domain `User` remains the salon account of record.
- ASP.NET Core Identity (`ApplicationUser`) is synced for roles/store; passwords stay BCrypt-compatible.
- JWT access token + refresh token (`RefreshTokens` table).
- Policies: `OwnerOnly`, `OwnerOrReception`, `AuthenticatedStaff`.
- JWT key must come from User Secrets / env in non-dev (`Jwt:Key`).

## Database

- Default connection (dev): `(localdb)\MSSQLLocalDB` / database `SalonManagementDb`
- Previous `localhost\MSSQLSERVER02` was not available; connection string updated accordingly.
- All migrations applied through `20261121185253_Ef11ModelSnapshotSync`.

```bash
dotnet ef database update -p Salon.Infrastructure -s Salon.API
```

Override for tooling:

```bash
set SALON_CONNECTION=Server=...
dotnet ef database update -p Salon.Infrastructure -s Salon.API
```

## Dev secrets

No guardes `Jwt:Key` ni cuentas en el código, en `appsettings` ni en User Secrets. Pasa la clave solo en el entorno del proceso:

```bash
set Jwt__Key=YOUR_LONG_RANDOM_SECRET_AT_LEAST_32_CHARS
```

Login accounts are **never hardcoded**. First Owner bootstrap: see `BOOTSTRAP_OWNER.md`.
